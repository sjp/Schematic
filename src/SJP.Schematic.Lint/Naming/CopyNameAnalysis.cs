using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SJP.Schematic.Core;

namespace SJP.Schematic.Lint.Naming;

/// <summary>
/// An object name that one of the copy-detection rules may report on.
/// </summary>
/// <param name="ObjectName">The name of the object.</param>
/// <param name="ObjectDescription">What kind of object it is, such as <c>table</c> or <c>view</c>, as used in a message.</param>
/// <param name="IsRoutine">Whether the object is a routine, whose names read as actions rather than as things.</param>
/// <param name="IsReportable">
/// Whether the object may be reported. An object that may not, such as a table partition, still
/// counts as an original that a reportable object was copied from.
/// </param>
internal sealed record CopyNameCandidate(Identifier ObjectName, string ObjectDescription, bool IsRoutine, bool IsReportable)
{
    public static IReadOnlyList<CopyNameCandidate> FromTables(IEnumerable<IRelationalDatabaseTable> tables)
    {
        // Partitions and system-versioned history tables are named after their parent by design,
        // usually with a date or a number, and a temporary table was declared temporary on
        // purpose. Each is what it says it is, rather than a copy someone forgot to remove.
        return tables
            .Select(static t => new CopyNameCandidate(
                t.Name,
                "table",
                false,
                t.Kind is not (TableKind.Partition or TableKind.History or TableKind.Temporary)))
            .ToList();
    }

    public static IReadOnlyList<CopyNameCandidate> FromViews(IEnumerable<IDatabaseView> views)
    {
        return views.Select(static v => new CopyNameCandidate(v.Name, "view", false, true)).ToList();
    }

    public static IReadOnlyList<CopyNameCandidate> FromSequences(IEnumerable<IDatabaseSequence> sequences)
    {
        return sequences.Select(static s => new CopyNameCandidate(s.Name, "sequence", false, true)).ToList();
    }

    public static IReadOnlyList<CopyNameCandidate> FromSynonyms(IEnumerable<IDatabaseSynonym> synonyms)
    {
        return synonyms.Select(static s => new CopyNameCandidate(s.Name, "synonym", false, true)).ToList();
    }

    public static IReadOnlyList<CopyNameCandidate> FromRoutines(IEnumerable<IDatabaseRoutine> routines)
    {
        return routines.Select(static r => new CopyNameCandidate(r.Name, "routine", true, true)).ToList();
    }

    public static IReadOnlyList<CopyNameCandidate> FromSchemas(IEnumerable<IDatabaseSchema> schemas)
    {
        // System schemas belong to the server, and PostgreSQL's include a pg_temp_N for every
        // session that ever made a temporary table. None of them were named by a user.
        return schemas
            .Where(static s => !s.IsSystem)
            .Select(static s => new CopyNameCandidate(s.Name, "schema", false, true))
            .ToList();
    }

    public static IReadOnlyList<CopyNameCandidate> FromUserDefinedTypes(IEnumerable<DatabaseUserDefinedType> userDefinedTypes)
    {
        return userDefinedTypes.Select(static t => new CopyNameCandidate(t.Name, "user-defined type", false, true)).ToList();
    }
}

/// <summary>
/// A run of words in a name that one of the copy-detection rules matched.
/// </summary>
/// <param name="Text">The matched text, exactly as it was written in the name.</param>
/// <param name="Start">The index of the first matched word.</param>
/// <param name="Count">The number of words matched.</param>
/// <param name="Remainder">
/// For a marker written onto the end of a word without a separator (<c>ordersbak</c>), the part of
/// the word that is left once the marker is taken off. <see langword="null" /> when whole words matched.
/// </param>
internal sealed record CopyNameMatch(string Text, int Start, int Count, string? Remainder = null);

/// <summary>
/// The result of examining one object name for the ways a backup, temporary or point-in-time copy
/// tends to be named.
/// </summary>
internal sealed class AnalysedCopyName
{
    public AnalysedCopyName(CopyNameCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        Candidate = candidate;

        var name = candidate.ObjectName.LocalName;
        var words = NameTokenizer.TokenizeWithPositions(name);

        Key = CopyNameAnalysis.CreateKey(words.Select(static w => w.Text));
        Markers = CopyNameAnalysis.FindMarkers(name, words, candidate.IsRoutine);
        DateStamp = CopyNameAnalysis.FindDateStamp(name, words);
        NumberedCopyKey = CopyNameAnalysis.GetNumberedCopyKey(words, DateStamp);
        OriginalKey = CopyNameAnalysis.GetOriginalKey(words, Markers, DateStamp);
    }

    public CopyNameCandidate Candidate { get; }

    /// <summary>
    /// The words of the whole name, lower-cased and joined with single spaces, so that names that
    /// differ only in case and separators share a key.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// The words that mark the name as a backup, temporary or obsolete object, in the order they appear.
    /// </summary>
    public IReadOnlyList<CopyNameMatch> Markers { get; }

    /// <summary>
    /// The first date stamp in the name, if any.
    /// </summary>
    public CopyNameMatch? DateStamp { get; }

    /// <summary>
    /// The key the name has once a trailing number or version is taken off, when it ends in one.
    /// </summary>
    public string? NumberedCopyKey { get; }

    /// <summary>
    /// The key the name has once every marker, the date stamp and any trailing number are taken
    /// off. <see langword="null" /> when nothing was taken off or nothing would remain.
    /// </summary>
    public string? OriginalKey { get; }
}

/// <summary>
/// The names of one kind of object, examined together so that a copy can be matched with the
/// object it was copied from.
/// </summary>
internal sealed class CopyNameCorpus
{
    private readonly Dictionary<string, List<Identifier>> _objectNamesByKey;

    public CopyNameCorpus(IEnumerable<CopyNameCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        // Ordered so that repeated runs over the same schema produce identical reports, and so
        // that when several originals are equally good the choice does not depend on load order.
        Names = candidates
            .OrderBy(static c => c.ObjectName)
            .Select(static c => new AnalysedCopyName(c))
            .ToList();

        _objectNamesByKey = new Dictionary<string, List<Identifier>>(StringComparer.Ordinal);
        foreach (var name in Names)
        {
            if (!_objectNamesByKey.TryGetValue(name.Key, out var objectNames))
            {
                objectNames = [];
                _objectNamesByKey[name.Key] = objectNames;
            }

            objectNames.Add(name.Candidate.ObjectName);
        }
    }

    public IReadOnlyList<AnalysedCopyName> Names { get; }

    /// <summary>
    /// Finds the object whose whole name has the given key, preferring one in the same schema as
    /// the copy.
    /// </summary>
    /// <param name="copy">The name of the object that looks like a copy.</param>
    /// <param name="key">The key the original's name should have.</param>
    /// <returns>The name of the original object, or <see langword="null" /> when there is none.</returns>
    public Identifier? FindOriginal(AnalysedCopyName copy, string? key)
    {
        ArgumentNullException.ThrowIfNull(copy);

        if (key == null || !_objectNamesByKey.TryGetValue(key, out var objectNames))
            return null;

        var copyName = copy.Candidate.ObjectName;
        Identifier? best = null;

        // The candidates are already in name order, so the first one in the copy's own schema is
        // the answer, and failing that the first one anywhere.
        foreach (var objectName in objectNames)
        {
            if (objectName == copyName)
                continue;

            if (string.Equals(objectName.Schema, copyName.Schema, StringComparison.Ordinal))
                return objectName;

            best ??= objectName;
        }

        return best;
    }
}

/// <summary>
/// Recognises the ways a backup, temporary or point-in-time copy of a database object tends to be named.
/// </summary>
/// <remarks>
/// Everything here works on whole words as <see cref="NameTokenizer"/> reads them, never on
/// substrings, so that <c>temperature</c>, <c>template</c>, <c>threshold</c> and <c>bakery</c> are
/// left alone.
/// </remarks>
internal static class CopyNameAnalysis
{
    // Abbreviations with no other meaning in a name, which mark a copy wherever they appear and
    // whatever kind of object they name.
    private static readonly FrozenSet<string> AbbreviationMarkers = FrozenSet.Create(
        StringComparer.Ordinal,
        "bak", "bck", "bkp", "bkup"
    );

    // Words that mark a copy, or an object nobody should still be using. A routine name describes
    // what the routine does, and these words are often the thing it acts on (purge_old_rows,
    // create_temp_tables, backup_database, drop_unused_indexes), so for routines they only count
    // as the last word of a longer name (calc_totals_old).
    private static readonly FrozenSet<string> WordMarkers = FrozenSet.Create(
        StringComparer.Ordinal,
        "backup", "backups",
        "tmp", "temp", "temporary", "scratch",
        "old", "orig", "dup",
        "todelete", "todrop", "deleteme",
        "deprecated", "obsolete", "unused"
    );

    // Words that only mark a copy as the last word of a name: orders_copy is a copy, while
    // copy_jobs is more likely a queue of copy jobs.
    private static readonly FrozenSet<string> TrailingWordMarkers = FrozenSet.Create(
        StringComparer.Ordinal,
        "copy"
    );

    // Phrases spread over several words. Only the ones that describe the object itself apply to
    // routines: a routine called mark_rows_to_delete is not itself waiting to be deleted.
    private static readonly Phrase[] PhraseMarkers =
    [
        new(["do", "not", "use"], AppliesToRoutines: true),
        new(["dont", "use"], AppliesToRoutines: true),
        new(["delete", "me"], AppliesToRoutines: true),
        new(["copy", "of"], AppliesToRoutines: false),
        new(["to", "delete"], AppliesToRoutines: false),
        new(["to", "drop"], AppliesToRoutines: false),
    ];

    // Markers that are also recognised written onto the end of a word without a separator
    // (ordersbak, customerstmp). Longest first, so that bkup is not read as a word ending in up.
    private static readonly string[] SuffixMarkers = ["backup", "bkup", "bak", "bkp", "tmp"];

    // The part of a word left once a suffix marker is taken off must be at least this long, so
    // that a short word that happens to end the same way is not split.
    private const int MinimumSuffixRemainderLength = 3;

    private static readonly FrozenSet<string> VersionWords = FrozenSet.Create(
        StringComparer.Ordinal,
        "v", "ver", "version", "rev"
    );

    private static readonly FrozenDictionary<string, int> MonthsByName = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["jan"] = 1, ["january"] = 1,
        ["feb"] = 2, ["february"] = 2,
        ["mar"] = 3, ["march"] = 3,
        ["apr"] = 4, ["april"] = 4,
        ["may"] = 5,
        ["jun"] = 6, ["june"] = 6,
        ["jul"] = 7, ["july"] = 7,
        ["aug"] = 8, ["august"] = 8,
        ["sep"] = 9, ["sept"] = 9, ["september"] = 9,
        ["oct"] = 10, ["october"] = 10,
        ["nov"] = 11, ["november"] = 11,
        ["dec"] = 12, ["december"] = 12,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    // Four-digit years outside this range are far more likely to be something else: a code page
    // (1252), a standard (3166) or a port (8080).
    private const int MinimumYear = 1980;
    private const int MaximumYear = 2099;

    // Ten-digit Unix timestamps from the start of 2000 up to the end of MaximumYear.
    private const long MinimumUnixTimestamp = 946_684_800;
    private const long MaximumUnixTimestamp = 4_102_444_799;

    public static string CreateKey(IEnumerable<string> words) => string.Join(' ', words);

    public static IReadOnlyList<CopyNameMatch> FindMarkers(string name, IReadOnlyList<NameWord> words, bool isRoutine)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(words);

        var matches = new List<CopyNameMatch>();
        var lastIndex = words.Count - 1;
        var start = 0;

        // Names sorted to the end of a listing on purpose (zz_orders, xx_customers).
        if (words.Count > 1 && IsRepeatedLetter(words[0].Text))
        {
            matches.Add(CreateMatch(name, words, 0, 1));
            start = 1;
        }

        while (start < words.Count)
        {
            var phraseLength = MatchPhrase(words, start, isRoutine);
            if (phraseLength > 0)
            {
                matches.Add(CreateMatch(name, words, start, phraseLength));
                start += phraseLength;
                continue;
            }

            var word = words[start].Text;
            var isLast = start == lastIndex;

            var isMarker = AbbreviationMarkers.Contains(word)
                || (TrailingWordMarkers.Contains(word) && isLast && lastIndex > 0)
                || (WordMarkers.Contains(word) && (!isRoutine || (isLast && lastIndex > 0)));
            if (isMarker)
            {
                matches.Add(CreateMatch(name, words, start, 1));
            }
            else if (isLast)
            {
                var suffixMatch = MatchSuffix(name, words[start], start);
                if (suffixMatch != null)
                    matches.Add(suffixMatch);
            }

            start++;
        }

        return matches;
    }

    public static CopyNameMatch? FindDateStamp(string name, IReadOnlyList<NameWord> words)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(words);

        for (var i = 0; i < words.Count; i++)
        {
            var length = MatchDate(words, i);
            if (length == 0)
                continue;

            length += MatchTime(words, i + length);
            return CreateMatch(name, words, i, length);
        }

        return null;
    }

    public static string? GetNumberedCopyKey(IReadOnlyList<NameWord> words, CopyNameMatch? dateStamp)
    {
        ArgumentNullException.ThrowIfNull(words);

        if (words.Count < 2 || !IsDigits(words[^1].Text))
            return null;

        // A trailing date is a date stamp, which has a rule of its own.
        if (dateStamp != null && dateStamp.Start + dateStamp.Count == words.Count)
            return null;

        var baseLength = words.Count - 1;
        if (baseLength >= 2 && VersionWords.Contains(words[baseLength - 1].Text))
            baseLength--;

        var baseWords = words.Take(baseLength).Select(static w => w.Text).ToList();

        // A name made only of numbers has nothing left to be the name of an original.
        if (!baseWords.Any(static w => w.Any(char.IsLetter)))
            return null;

        return CreateKey(baseWords);
    }

    public static string? GetOriginalKey(IReadOnlyList<NameWord> words, IReadOnlyList<CopyNameMatch> markers, CopyNameMatch? dateStamp)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(markers);

        if (markers.Count == 0 && dateStamp == null)
            return null;

        var remaining = words.Select(static w => (string?)w.Text).ToArray();

        foreach (var marker in markers)
        {
            if (marker.Remainder != null)
            {
                remaining[marker.Start] = marker.Remainder;
                continue;
            }

            for (var i = marker.Start; i < marker.Start + marker.Count; i++)
                remaining[i] = null;
        }

        if (dateStamp != null)
        {
            for (var i = dateStamp.Start; i < dateStamp.Start + dateStamp.Count; i++)
                remaining[i] = null;
        }

        var originalWords = remaining.OfType<string>().ToList();

        // A copy is often numbered as well as marked (orders_bak_2), and the number is no more
        // part of the original's name than the marker is.
        if (originalWords.Count > 1 && IsDigits(originalWords[^1]))
        {
            originalWords.RemoveAt(originalWords.Count - 1);
            if (originalWords.Count > 1 && VersionWords.Contains(originalWords[^1]))
                originalWords.RemoveAt(originalWords.Count - 1);
        }

        if (!originalWords.Any(static w => w.Any(char.IsLetter)))
            return null;

        return CreateKey(originalWords);
    }

    private static int MatchPhrase(IReadOnlyList<NameWord> words, int start, bool isRoutine)
    {
        foreach (var phrase in PhraseMarkers)
        {
            if (isRoutine && !phrase.AppliesToRoutines)
                continue;
            if (start + phrase.Words.Length > words.Count)
                continue;

            var matched = true;
            for (var i = 0; i < phrase.Words.Length; i++)
            {
                if (!string.Equals(words[start + i].Text, phrase.Words[i], StringComparison.Ordinal))
                {
                    matched = false;
                    break;
                }
            }

            if (matched)
                return phrase.Words.Length;
        }

        return 0;
    }

    private static CopyNameMatch? MatchSuffix(string name, NameWord word, int index)
    {
        if (!word.Text.All(char.IsLetter))
            return null;

        foreach (var suffix in SuffixMarkers)
        {
            if (word.Text.Length < suffix.Length + MinimumSuffixRemainderLength
                || !word.Text.EndsWith(suffix, StringComparison.Ordinal))
            {
                continue;
            }

            var text = name.Substring(word.Start + word.Length - suffix.Length, suffix.Length);
            var remainder = word.Text[..^suffix.Length];
            return new CopyNameMatch(text, index, 1, remainder);
        }

        return null;
    }

    private static bool IsRepeatedLetter(string word)
    {
        return word.Length >= 2
            && (word[0] == 'z' || word[0] == 'x')
            && word.All(c => c == word[0]);
    }

    /// <summary>
    /// Determines how many words, starting at <paramref name="index"/>, form a date.
    /// </summary>
    /// <returns>The number of words in the date, or zero when no date starts there.</returns>
    private static int MatchDate(IReadOnlyList<NameWord> words, int index)
    {
        var word = words[index].Text;

        // A month name needs a four-digit year beside it: may, mar and dec are words in their own
        // right, and a month with no year is not a point in time.
        if (MonthsByName.ContainsKey(word))
            return index + 1 < words.Count && IsYear(words[index + 1].Text) ? 2 : 0;

        if (!IsDigits(word))
            return 0;

        // 15jan2024 and 2024jan15, with the day optional in the second.
        if (index + 2 < words.Count
            && IsDay(word)
            && MonthsByName.ContainsKey(words[index + 1].Text)
            && IsYear(words[index + 2].Text))
        {
            return 3;
        }

        if (index + 1 < words.Count && IsYear(word) && MonthsByName.ContainsKey(words[index + 1].Text))
            return index + 2 < words.Count && IsDay(words[index + 2].Text) ? 3 : 2;

        switch (word.Length)
        {
            case 6 when IsYearMonth(word) || IsShortYearMonthDay(word):
            case 8 when IsEightDigitDate(word):
            case 10 when IsUnixTimestamp(word):
            case 12 when IsEightDigitDate(word[..8]) && IsTime(word[8..]):
            case 14 when IsEightDigitDate(word[..8]) && IsTime(word[8..]):
                return 1;
        }

        if (index + 2 < words.Count)
        {
            var second = words[index + 1].Text;
            var third = words[index + 2].Text;

            // 2024_01_15, or 15_01_2024 and 01_15_2024.
            if (IsDigits(second) && IsDigits(third))
            {
                if (word.Length == 4 && second.Length <= 2 && third.Length <= 2 && IsDate(word, second, third))
                    return 3;
                if (word.Length <= 2 && second.Length <= 2 && third.Length == 4 && (IsDate(third, second, word) || IsDate(third, word, second)))
                    return 3;
            }
        }

        // 2024_01. The month must be written with two digits: 2024_1 reads at least as well as a
        // year and a version.
        if (index + 1 < words.Count && word.Length == 4)
        {
            var second = words[index + 1].Text;
            if (second.Length == 2 && IsDigits(second) && IsYear(word) && IsMonth(second))
                return 2;
        }

        return 0;
    }

    /// <summary>
    /// Determines how many words, starting at <paramref name="index"/>, form a time of day
    /// following a date, as in <c>20240115_1430</c> or <c>2024_01_15_14_30</c>.
    /// </summary>
    private static int MatchTime(IReadOnlyList<NameWord> words, int index)
    {
        if (index >= words.Count)
            return 0;

        var word = words[index].Text;
        if (word.Length is 4 or 6 && IsTime(word))
            return 1;

        // Hours, minutes and seconds as separate two-digit words.
        var count = 0;
        while (count < 3 && index + count < words.Count)
        {
            var part = words[index + count].Text;
            if (part.Length != 2 || !IsDigits(part))
                break;

            var value = int.Parse(part, CultureInfo.InvariantCulture);
            if (value > (count == 0 ? 23 : 59))
                break;

            count++;
        }

        // A single two-digit word after a date is as likely a copy number as an hour.
        return count >= 2 ? count : 0;
    }

    private static bool IsDigits(string word) => word.Length > 0 && word.All(char.IsAsciiDigit);

    private static bool IsYear(string word)
    {
        return word.Length == 4
            && IsDigits(word)
            && int.Parse(word, CultureInfo.InvariantCulture) is >= MinimumYear and <= MaximumYear;
    }

    private static bool IsMonth(string word)
    {
        return IsDigits(word) && int.Parse(word, CultureInfo.InvariantCulture) is >= 1 and <= 12;
    }

    private static bool IsDay(string word)
    {
        return word.Length <= 2 && IsDigits(word) && int.Parse(word, CultureInfo.InvariantCulture) is >= 1 and <= 31;
    }

    private static bool IsDate(string year, string month, string day)
    {
        if (!IsYear(year) || !IsMonth(month) || !IsDigits(day))
            return false;

        var yearValue = int.Parse(year, CultureInfo.InvariantCulture);
        var monthValue = int.Parse(month, CultureInfo.InvariantCulture);
        var dayValue = int.Parse(day, CultureInfo.InvariantCulture);

        return dayValue >= 1 && dayValue <= DateTime.DaysInMonth(yearValue, monthValue);
    }

    // yyyymmdd, ddmmyyyy or mmddyyyy.
    private static bool IsEightDigitDate(string word)
    {
        return IsDigits(word)
            && (IsDate(word[..4], word[4..6], word[6..])
                || IsDate(word[4..], word[2..4], word[..2])
                || IsDate(word[4..], word[..2], word[2..4]));
    }

    // yyyymm.
    private static bool IsYearMonth(string word) => IsYear(word[..4]) && IsMonth(word[4..]);

    // yymmdd. A two-digit year is read as this century, which only matters for 29 February.
    private static bool IsShortYearMonthDay(string word)
    {
        return IsDigits(word) && IsDate("20" + word[..2], word[2..4], word[4..]);
    }

    private static bool IsUnixTimestamp(string word)
    {
        return long.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            && value is >= MinimumUnixTimestamp and <= MaximumUnixTimestamp;
    }

    // hhmm or hhmmss.
    private static bool IsTime(string word)
    {
        if (word.Length is not (4 or 6) || !IsDigits(word))
            return false;

        var hours = int.Parse(word[..2], CultureInfo.InvariantCulture);
        var minutes = int.Parse(word[2..4], CultureInfo.InvariantCulture);
        var seconds = word.Length == 6 ? int.Parse(word[4..], CultureInfo.InvariantCulture) : 0;

        return hours <= 23 && minutes <= 59 && seconds <= 59;
    }

    private static CopyNameMatch CreateMatch(string name, IReadOnlyList<NameWord> words, int start, int count)
    {
        var first = words[start];
        var last = words[start + count - 1];
        var text = name.Substring(first.Start, last.Start + last.Length - first.Start);

        return new CopyNameMatch(text, start, count);
    }

    private sealed record Phrase(string[] Words, bool AppliesToRoutines);
}
