using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SJP.Schematic.Core;
using SJP.Schematic.Lint.Naming;

namespace SJP.Schematic.Lint.Rules;

/// <summary>
/// A linting rule which reports objects whose names mark them as a backup, temporary or obsolete copy.
/// </summary>
/// <remarks>
/// <para>
/// Names are matched word by word, so <c>orders_bak</c>, <c>OrdersTmp</c>, <c>old_orders</c>,
/// <c>zz_orders</c> and <c>orders_do_not_use</c> are reported while <c>temperature</c>,
/// <c>template</c> and <c>threshold</c> are not. The markers include abbreviations (<c>bak</c>,
/// <c>bkp</c>, <c>tmp</c>), words (<c>backup</c>, <c>temp</c>, <c>old</c>, <c>scratch</c>,
/// <c>deprecated</c>, <c>unused</c>) and phrases (<c>copy of</c>, <c>to delete</c>,
/// <c>do not use</c>).
/// </para>
/// <para>
/// A routine name describes what the routine does, and these words are often what it acts on:
/// <c>purge_old_rows</c>, <c>create_temp_tables</c>, <c>backup_database</c>. For routines a word
/// only counts as the last word of a longer name (<c>calc_totals_old</c>), while an abbreviation
/// such as <c>bak</c> counts anywhere.
/// </para>
/// <para>
/// Table partitions, system-versioned history tables and temporary tables are not reported, as
/// each of those is named the way it is on purpose. When the rest of the name is the name of
/// another object of the same kind, the message names it as the likely original. Each
/// <c>Analyse</c> method is its own corpus, so a view is only matched with another view.
/// </para>
/// </remarks>
/// <seealso cref="Rule"/>
/// <seealso cref="DateStampedNameRule"/>
/// <seealso cref="NumberedCopyNameRule"/>
public class BackupOrTemporaryNameRule : Rule, ITableRule, IViewRule, ISequenceRule, ISynonymRule, IRoutineRule, ISchemaRule, IUserDefinedTypeRule
{
    /// <summary>
    /// The default level for reporting this rule.
    /// </summary>
    public const RuleLevel DefaultLevel = RuleLevel.Warning;

    /// <summary>
    /// Initializes a new instance of the <see cref="BackupOrTemporaryNameRule"/> class.
    /// </summary>
    /// <param name="level">The reporting level, or <see langword="null" /> to use <see cref="DefaultLevel"/>.</param>
    public BackupOrTemporaryNameRule(RuleLevel? level = null)
        : base(RuleId, RuleTitle, level ?? DefaultLevel)
    {
    }

    /// <summary>
    /// Analyses database tables. Reports messages when a table's name marks it as a backup, temporary or obsolete copy.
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
    /// Analyses database views. Reports messages when a view's name marks it as a backup, temporary or obsolete copy.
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
    /// Analyses database sequences. Reports messages when a sequence's name marks it as a backup, temporary or obsolete copy.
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
    /// Analyses database synonyms. Reports messages when a synonym's name marks it as a backup, temporary or obsolete copy.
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
    /// Analyses database routines. Reports messages when a routine's name marks it as a backup, temporary or obsolete copy.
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
    /// Analyses database schemas. Reports messages when a schema's name marks it as holding backup, temporary or obsolete objects.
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
    /// Analyses user-defined types. Reports messages when a type's name marks it as a backup, temporary or obsolete copy.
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
            if (!name.Candidate.IsReportable || name.Markers.Count == 0)
                continue;

            var original = corpus.FindOriginal(name, name.OriginalKey);
            messages.Add(BuildMessage(name.Candidate.ObjectName, name.Candidate.ObjectDescription, name.Markers[0].Text, original));
        }

        return Task.FromResult<IReadOnlyCollection<IRuleMessage>>(messages);
    }

    /// <summary>
    /// Builds the message used for reporting.
    /// </summary>
    /// <param name="objectName">The name of the object.</param>
    /// <param name="objectDescription">What kind of object it is, such as <c>table</c> or <c>view</c>.</param>
    /// <param name="marker">The part of the name that marks it as a copy, as written in the name.</param>
    /// <param name="originalName">The name of the object it appears to be a copy of, or <see langword="null" /> when there is none.</param>
    /// <returns>A formatted linting message.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="objectName"/> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="objectDescription"/> or <paramref name="marker"/> is <see langword="null" />, empty or whitespace.</exception>
    protected virtual IRuleMessage BuildMessage(Identifier objectName, string objectDescription, string marker, Identifier? originalName)
    {
        ArgumentNullException.ThrowIfNull(objectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(marker);

        var original = originalName != null
            ? $" It appears to be a copy of the {objectDescription} {originalName}."
            : string.Empty;
        var messageText = $"The {objectDescription} {objectName} has a name containing '{marker}', which suggests a backup, temporary or obsolete copy.{original} Consider removing it if it is no longer needed.";
        return new RuleMessage(RuleId, RuleTitle, Level, messageText, objectName);
    }

    /// <summary>
    /// The rule identifier.
    /// </summary>
    /// <value>A rule identifier.</value>
    protected static string RuleId => "SCHEMATIC0043";

    /// <summary>
    /// Gets the rule title.
    /// </summary>
    /// <value>The rule title.</value>
    protected static string RuleTitle => "Name suggests a backup, temporary or obsolete object.";
}
