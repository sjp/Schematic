using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SJP.Schematic.Core;
using SJP.Schematic.Lint.Naming;

namespace SJP.Schematic.Lint.Rules;

/// <summary>
/// A linting rule which reports objects whose names carry a date stamp, the usual mark of a point-in-time copy.
/// </summary>
/// <remarks>
/// <para>
/// Recognised dates are <c>yyyymmdd</c>, <c>ddmmyyyy</c> and <c>mmddyyyy</c> written as one number,
/// <c>yyyymm</c> and <c>yymmdd</c>, the same split into words (<c>2024_01_15</c>, <c>15_01_2024</c>,
/// <c>2024_01</c>), a month name beside a four-digit year (<c>jan2024</c>, <c>15_jan_2024</c>,
/// <c>2024_jan</c>), and ten-digit Unix timestamps. A time of day may follow the date
/// (<c>20240115_1430</c>). Every candidate is checked to be a real calendar date with a year from
/// 1980 to 2099, so an arbitrary run of digits is not mistaken for one.
/// </para>
/// <para>
/// A year on its own (<c>sales_2023</c>) is not treated as a date stamp, because yearly tables are
/// often deliberate. When the rest of the name is the name of another object,
/// <see cref="NumberedCopyNameRule"/> reports it instead. Quarters (<c>q1_2024</c>) are left alone
/// for the same reason.
/// </para>
/// <para>
/// Table partitions, system-versioned history tables and temporary tables are not reported, as
/// partitions in particular are commonly named by date. When the rest of the name is the name of
/// another object of the same kind, the message names it as the likely original.
/// </para>
/// </remarks>
/// <seealso cref="Rule"/>
/// <seealso cref="BackupOrTemporaryNameRule"/>
/// <seealso cref="NumberedCopyNameRule"/>
public class DateStampedNameRule : Rule, ITableRule, IViewRule, ISequenceRule, ISynonymRule, IRoutineRule, ISchemaRule, IUserDefinedTypeRule
{
    /// <summary>
    /// The default level for reporting this rule.
    /// </summary>
    public const RuleLevel DefaultLevel = RuleLevel.Warning;

    /// <summary>
    /// Initializes a new instance of the <see cref="DateStampedNameRule"/> class.
    /// </summary>
    /// <param name="level">The reporting level, or <see langword="null" /> to use <see cref="DefaultLevel"/>.</param>
    public DateStampedNameRule(RuleLevel? level = null)
        : base(RuleId, RuleTitle, level ?? DefaultLevel)
    {
    }

    /// <summary>
    /// Analyses database tables. Reports messages when a table's name carries a date stamp.
    /// </summary>
    /// <param name="tables">A set of database tables.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tables"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseTables(IReadOnlyCollection<IRelationalDatabaseTable> tables, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tables);

        return Analyse(CopyNameCandidate.FromTables(tables));
    }

    /// <summary>
    /// Analyses database views. Reports messages when a view's name carries a date stamp.
    /// </summary>
    /// <param name="views">A set of database views.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="views"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseViews(IReadOnlyCollection<IDatabaseView> views, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(views);

        return Analyse(CopyNameCandidate.FromViews(views));
    }

    /// <summary>
    /// Analyses database sequences. Reports messages when a sequence's name carries a date stamp.
    /// </summary>
    /// <param name="sequences">A set of database sequences.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="sequences"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseSequences(IReadOnlyCollection<IDatabaseSequence> sequences, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sequences);

        return Analyse(CopyNameCandidate.FromSequences(sequences));
    }

    /// <summary>
    /// Analyses database synonyms. Reports messages when a synonym's name carries a date stamp.
    /// </summary>
    /// <param name="synonyms">A set of database synonyms.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="synonyms"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseSynonyms(IReadOnlyCollection<IDatabaseSynonym> synonyms, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(synonyms);

        return Analyse(CopyNameCandidate.FromSynonyms(synonyms));
    }

    /// <summary>
    /// Analyses database routines. Reports messages when a routine's name carries a date stamp.
    /// </summary>
    /// <param name="routines">A set of database routines.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="routines"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseRoutines(IReadOnlyCollection<IDatabaseRoutine> routines, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(routines);

        return Analyse(CopyNameCandidate.FromRoutines(routines));
    }

    /// <summary>
    /// Analyses database schemas. Reports messages when a schema's name carries a date stamp.
    /// </summary>
    /// <param name="schemas">A set of database schemas.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="schemas"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseSchemas(IReadOnlyCollection<IDatabaseSchema> schemas, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(schemas);

        return Analyse(CopyNameCandidate.FromSchemas(schemas));
    }

    /// <summary>
    /// Analyses user-defined types. Reports messages when a type's name carries a date stamp.
    /// </summary>
    /// <param name="userDefinedTypes">A set of user-defined types.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="userDefinedTypes"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseUserDefinedTypes(IReadOnlyCollection<DatabaseUserDefinedType> userDefinedTypes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userDefinedTypes);

        return Analyse(CopyNameCandidate.FromUserDefinedTypes(userDefinedTypes));
    }

    private Task<IReadOnlyCollection<IRuleMessage>> Analyse(IReadOnlyCollection<CopyNameCandidate> candidates)
    {
        var corpus = new CopyNameCorpus(candidates);
        var messages = new List<IRuleMessage>();

        foreach (var name in corpus.Names)
        {
            if (!name.Candidate.IsReportable || name.DateStamp == null)
                continue;

            var original = corpus.FindOriginal(name, name.OriginalKey);
            messages.Add(BuildMessage(name.Candidate.ObjectName, name.Candidate.ObjectDescription, name.DateStamp.Text, original));
        }

        return Task.FromResult<IReadOnlyCollection<IRuleMessage>>(messages);
    }

    /// <summary>
    /// Builds the message used for reporting.
    /// </summary>
    /// <param name="objectName">The name of the object.</param>
    /// <param name="objectDescription">What kind of object it is, such as <c>table</c> or <c>view</c>.</param>
    /// <param name="dateStamp">The part of the name that looks like a date, as written in the name.</param>
    /// <param name="originalName">The name of the object it appears to be a copy of, or <see langword="null" /> when there is none.</param>
    /// <returns>A formatted linting message.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="objectName"/> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="objectDescription"/> or <paramref name="dateStamp"/> is <see langword="null" />, empty or whitespace.</exception>
    protected virtual IRuleMessage BuildMessage(Identifier objectName, string objectDescription, string dateStamp, Identifier? originalName)
    {
        ArgumentNullException.ThrowIfNull(objectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(dateStamp);

        var original = originalName != null
            ? $" It appears to be a copy of the {objectDescription} {originalName}."
            : string.Empty;
        var messageText = $"The {objectDescription} {objectName} has a name containing '{dateStamp}', which looks like a date stamp and suggests a point-in-time copy.{original} Consider removing it if it is no longer needed.";
        return new RuleMessage(RuleId, RuleTitle, Level, messageText, objectName);
    }

    /// <summary>
    /// The rule identifier.
    /// </summary>
    /// <value>A rule identifier.</value>
    protected static string RuleId => "SCHEMATIC0044";

    /// <summary>
    /// Gets the rule title.
    /// </summary>
    /// <value>The rule title.</value>
    protected static string RuleTitle => "Name contains a date stamp.";
}
