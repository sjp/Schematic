using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SJP.Schematic.Core;
using SJP.Schematic.Core.Extensions;

namespace SJP.Schematic.Lint;

/// <summary>
/// A linter that applies database linting rules to a set of database objects.
/// </summary>
/// <seealso cref="IRelationalDatabaseLinter" />
public class RelationalDatabaseLinter : IRelationalDatabaseLinter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RelationalDatabaseLinter"/> class.
    /// </summary>
    /// <param name="rules">A set of database linting rules.</param>
    /// <exception cref="ArgumentNullException"><paramref name="rules"/> is <see langword="null" />.</exception>
    public RelationalDatabaseLinter(IEnumerable<IRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var materialisedRules = rules.ToList();

        Rules = materialisedRules;
        TableRules = materialisedRules.OfType<ITableRule>().ToList();
        ViewRules = materialisedRules.OfType<IViewRule>().ToList();
        SequenceRules = materialisedRules.OfType<ISequenceRule>().ToList();
        SynonymRules = materialisedRules.OfType<ISynonymRule>().ToList();
        RoutineRules = materialisedRules.OfType<IRoutineRule>().ToList();
        SchemaRules = materialisedRules.OfType<ISchemaRule>().ToList();
        UserDefinedTypeRules = materialisedRules.OfType<IUserDefinedTypeRule>().ToList();
    }

    /// <summary>
    /// Database linting rules.
    /// </summary>
    /// <value>The set of rules used to analyse database objects.</value>
    protected IEnumerable<IRule> Rules { get; }

    private IReadOnlyCollection<ITableRule> TableRules { get; }
    private IReadOnlyCollection<IViewRule> ViewRules { get; }
    private IReadOnlyCollection<ISequenceRule> SequenceRules { get; }
    private IReadOnlyCollection<ISynonymRule> SynonymRules { get; }
    private IReadOnlyCollection<IRoutineRule> RoutineRules { get; }
    private IReadOnlyCollection<ISchemaRule> SchemaRules { get; }
    private IReadOnlyCollection<IUserDefinedTypeRule> UserDefinedTypeRules { get; }

    /// <summary>
    /// Analyses a relational database.
    /// </summary>
    /// <param name="database">A relational database. Analysis will be performed on objects retrieved from the database.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="database"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseDatabase(IRelationalDatabase database, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);

        return AnalyseDatabaseCore(database, cancellationToken);
    }

    private async Task<IReadOnlyCollection<IRuleMessage>> AnalyseDatabaseCore(IRelationalDatabase database, CancellationToken cancellationToken)
    {
        var (
            tables,
            views,
            sequences,
            synonyms,
            routines,
            schemas,
            userDefinedTypes
        ) = await (
            database.GetAllTables(cancellationToken),
            database.GetAllViews(cancellationToken),
            database.GetAllSequences(cancellationToken),
            database.GetAllSynonyms(cancellationToken),
            database.GetAllRoutines(cancellationToken),
            // Schemas and user-defined types were linted later than the other kinds, and few rules
            // look at them, so they are only loaded when a rule will: a linter with none of those
            // rules costs the database nothing more than it did before they existed.
            SchemaRules.Count > 0
                ? database.GetAllSchemas(cancellationToken)
                : Task.FromResult<IReadOnlyCollection<IDatabaseSchema>>([]),
            UserDefinedTypeRules.Count > 0
                ? database.GetAllUserDefinedTypes(cancellationToken)
                : Task.FromResult<IReadOnlyCollection<DatabaseUserDefinedType>>([])
        ).WhenAll();

        var (
            tableMessagesByRule,
            viewMessagesByRule,
            sequenceMessagesByRule,
            synonymMessagesByRule,
            routineMessagesByRule,
            schemaMessagesByRule,
            userDefinedTypeMessagesByRule
        ) = await (
            TableRules.Select(tr => tr.AnalyseTables(tables, cancellationToken)).ToArray().WhenAll(),
            ViewRules.Select(vr => vr.AnalyseViews(views, cancellationToken)).ToArray().WhenAll(),
            SequenceRules.Select(sr => sr.AnalyseSequences(sequences, cancellationToken)).ToArray().WhenAll(),
            SynonymRules.Select(sr => sr.AnalyseSynonyms(synonyms, cancellationToken)).ToArray().WhenAll(),
            RoutineRules.Select(rr => rr.AnalyseRoutines(routines, cancellationToken)).ToArray().WhenAll(),
            SchemaRules.Select(sr => sr.AnalyseSchemas(schemas, cancellationToken)).ToArray().WhenAll(),
            UserDefinedTypeRules.Select(ur => ur.AnalyseUserDefinedTypes(userDefinedTypes, cancellationToken)).ToArray().WhenAll()
        ).WhenAll();

        // all evaluated, now to flatten + aggregate
        return tableMessagesByRule.SelectMany(_ => _)
            .Concat(viewMessagesByRule.SelectMany(_ => _))
            .Concat(sequenceMessagesByRule.SelectMany(_ => _))
            .Concat(synonymMessagesByRule.SelectMany(_ => _))
            .Concat(routineMessagesByRule.SelectMany(_ => _))
            .Concat(schemaMessagesByRule.SelectMany(_ => _))
            .Concat(userDefinedTypeMessagesByRule.SelectMany(_ => _))
            .ToList();
    }

    /// <summary>
    /// Analyses database tables.
    /// </summary>
    /// <param name="tables">A set of database tables.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tables"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseTables(IReadOnlyCollection<IRelationalDatabaseTable> tables, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tables);

        return AnalyseTablesCore(tables, cancellationToken);
    }

    private async Task<IReadOnlyCollection<IRuleMessage>> AnalyseTablesCore(IReadOnlyCollection<IRelationalDatabaseTable> tables, CancellationToken cancellationToken)
    {
        var messages = await TableRules
            .Select(tr => tr.AnalyseTables(tables, cancellationToken))
            .ToArray()
            .WhenAll();

        return messages
            .SelectMany(_ => _)
            .ToList();
    }

    /// <summary>
    /// Analyses database views.
    /// </summary>
    /// <param name="views">A set of database views.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="views"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseViews(IReadOnlyCollection<IDatabaseView> views, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(views);

        return AnalyseViewsCore(views, cancellationToken);
    }

    private async Task<IReadOnlyCollection<IRuleMessage>> AnalyseViewsCore(IReadOnlyCollection<IDatabaseView> views, CancellationToken cancellationToken)
    {
        var messages = await ViewRules
            .Select(vr => vr.AnalyseViews(views, cancellationToken))
            .ToArray()
            .WhenAll();

        return messages
            .SelectMany(_ => _)
            .ToList();
    }

    /// <summary>
    /// Analyses database sequences.
    /// </summary>
    /// <param name="sequences">A set of database sequences.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="sequences"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseSequences(IReadOnlyCollection<IDatabaseSequence> sequences, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sequences);

        return AnalyseSequencesCore(sequences, cancellationToken);
    }

    private async Task<IReadOnlyCollection<IRuleMessage>> AnalyseSequencesCore(IReadOnlyCollection<IDatabaseSequence> sequences, CancellationToken cancellationToken)
    {
        var messages = await SequenceRules
            .Select(sr => sr.AnalyseSequences(sequences, cancellationToken))
            .ToArray()
            .WhenAll();

        return messages
            .SelectMany(_ => _)
            .ToList();
    }

    /// <summary>
    /// Analyses database synonyms.
    /// </summary>
    /// <param name="synonyms">A set of database synonyms.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="synonyms"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseSynonyms(IReadOnlyCollection<IDatabaseSynonym> synonyms, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(synonyms);

        return AnalyseSynonymsCore(synonyms, cancellationToken);
    }

    private async Task<IReadOnlyCollection<IRuleMessage>> AnalyseSynonymsCore(IReadOnlyCollection<IDatabaseSynonym> synonyms, CancellationToken cancellationToken)
    {
        var messages = await SynonymRules
            .Select(sr => sr.AnalyseSynonyms(synonyms, cancellationToken))
            .ToArray()
            .WhenAll();

        return messages
            .SelectMany(_ => _)
            .ToList();
    }

    /// <summary>
    /// Analyses database routines.
    /// </summary>
    /// <param name="routines">A set of database routines.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="routines"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseRoutines(IReadOnlyCollection<IDatabaseRoutine> routines, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(routines);

        return AnalyseRoutinesCore(routines, cancellationToken);
    }

    private async Task<IReadOnlyCollection<IRuleMessage>> AnalyseRoutinesCore(IReadOnlyCollection<IDatabaseRoutine> routines, CancellationToken cancellationToken)
    {
        var messages = await RoutineRules
            .Select(rr => rr.AnalyseRoutines(routines, cancellationToken))
            .ToArray()
            .WhenAll();

        return messages
            .SelectMany(_ => _)
            .ToList();
    }

    /// <summary>
    /// Analyses database schemas.
    /// </summary>
    /// <param name="schemas">A set of database schemas.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="schemas"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseSchemas(IReadOnlyCollection<IDatabaseSchema> schemas, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(schemas);

        return AnalyseSchemasCore(schemas, cancellationToken);
    }

    private async Task<IReadOnlyCollection<IRuleMessage>> AnalyseSchemasCore(IReadOnlyCollection<IDatabaseSchema> schemas, CancellationToken cancellationToken)
    {
        var messages = await SchemaRules
            .Select(sr => sr.AnalyseSchemas(schemas, cancellationToken))
            .ToArray()
            .WhenAll();

        return messages
            .SelectMany(_ => _)
            .ToList();
    }

    /// <summary>
    /// Analyses user-defined types.
    /// </summary>
    /// <param name="userDefinedTypes">A set of user-defined types.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="userDefinedTypes"/> is <see langword="null" />.</exception>
    public Task<IReadOnlyCollection<IRuleMessage>> AnalyseUserDefinedTypes(IReadOnlyCollection<DatabaseUserDefinedType> userDefinedTypes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userDefinedTypes);

        return AnalyseUserDefinedTypesCore(userDefinedTypes, cancellationToken);
    }

    private async Task<IReadOnlyCollection<IRuleMessage>> AnalyseUserDefinedTypesCore(IReadOnlyCollection<DatabaseUserDefinedType> userDefinedTypes, CancellationToken cancellationToken)
    {
        var messages = await UserDefinedTypeRules
            .Select(ur => ur.AnalyseUserDefinedTypes(userDefinedTypes, cancellationToken))
            .ToArray()
            .WhenAll();

        return messages
            .SelectMany(_ => _)
            .ToList();
    }
}
