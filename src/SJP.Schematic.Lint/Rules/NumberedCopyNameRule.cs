using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SJP.Schematic.Core;
using SJP.Schematic.Lint.Naming;

namespace SJP.Schematic.Lint.Rules;

/// <summary>
/// A linting rule which reports objects whose names are another object's name with a number added, the usual mark of a copy.
/// </summary>
/// <remarks>
/// <para>
/// <c>orders2</c>, <c>orders_2</c>, <c>orders_v2</c> and <c>orders_2023</c> are reported when an
/// object called <c>orders</c> also exists. The original must exist: on its own a trailing number
/// says nothing, as <c>ipv4_ranges</c>, <c>sha256_hashes</c>, <c>oauth2_tokens</c> and
/// <c>address2</c> show. Names are compared word by word with case and separators ignored, so
/// <c>Orders2</c> matches <c>orders</c>, and an original in the copy's own schema is preferred to
/// one elsewhere.
/// </para>
/// <para>
/// A trailing date is a date stamp, which <see cref="DateStampedNameRule"/> reports. Table
/// partitions, system-versioned history tables and temporary tables are not reported, though they
/// can still be the original another table was copied from. Each <c>Analyse</c> method is its own
/// corpus, so a view is only matched with another view.
/// </para>
/// </remarks>
/// <seealso cref="Rule"/>
/// <seealso cref="BackupOrTemporaryNameRule"/>
/// <seealso cref="DateStampedNameRule"/>
public class NumberedCopyNameRule : Rule, ITableRule, IViewRule, ISequenceRule, ISynonymRule, IRoutineRule, ISchemaRule, IUserDefinedTypeRule
{
    /// <summary>
    /// The default level for reporting this rule.
    /// </summary>
    public const RuleLevel DefaultLevel = RuleLevel.Warning;

    /// <summary>
    /// Initializes a new instance of the <see cref="NumberedCopyNameRule"/> class.
    /// </summary>
    /// <param name="level">The reporting level, or <see langword="null" /> to use <see cref="DefaultLevel"/>.</param>
    public NumberedCopyNameRule(RuleLevel? level = null)
        : base(RuleId, RuleTitle, level ?? DefaultLevel)
    {
    }

    /// <summary>
    /// Analyses database tables. Reports messages when a table's name is another table's name with a number added.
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
    /// Analyses database views. Reports messages when a view's name is another view's name with a number added.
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
    /// Analyses database sequences. Reports messages when a sequence's name is another sequence's name with a number added.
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
    /// Analyses database synonyms. Reports messages when a synonym's name is another synonym's name with a number added.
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
    /// Analyses database routines. Reports messages when a routine's name is another routine's name with a number added.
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
    /// Analyses database schemas. Reports messages when a schema's name is another schema's name with a number added.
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
    /// Analyses user-defined types. Reports messages when a type's name is another type's name with a number added.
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
            if (!name.Candidate.IsReportable || name.NumberedCopyKey == null)
                continue;

            var original = corpus.FindOriginal(name, name.NumberedCopyKey);
            if (original != null)
                messages.Add(BuildMessage(name.Candidate.ObjectName, name.Candidate.ObjectDescription, original));
        }

        return Task.FromResult<IReadOnlyCollection<IRuleMessage>>(messages);
    }

    /// <summary>
    /// Builds the message used for reporting.
    /// </summary>
    /// <param name="objectName">The name of the object.</param>
    /// <param name="objectDescription">What kind of object it is, such as <c>table</c> or <c>view</c>.</param>
    /// <param name="originalName">The name of the object it appears to be a copy of.</param>
    /// <returns>A formatted linting message.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="objectName"/> or <paramref name="originalName"/> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="objectDescription"/> is <see langword="null" />, empty or whitespace.</exception>
    protected virtual IRuleMessage BuildMessage(Identifier objectName, string objectDescription, Identifier originalName)
    {
        ArgumentNullException.ThrowIfNull(objectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectDescription);
        ArgumentNullException.ThrowIfNull(originalName);

        var messageText = $"The {objectDescription} {objectName} has the same name as the {objectDescription} {originalName} apart from a trailing number, which suggests a copy. Consider removing it if it is no longer needed.";
        return new RuleMessage(RuleId, RuleTitle, Level, messageText, objectName);
    }

    /// <summary>
    /// The rule identifier.
    /// </summary>
    /// <value>A rule identifier.</value>
    protected static string RuleId => "SCHEMATIC0045";

    /// <summary>
    /// Gets the rule title.
    /// </summary>
    /// <value>The rule title.</value>
    protected static string RuleTitle => "Name is another object's name with a number added.";
}
