using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using SJP.Schematic.Core;

namespace SJP.Schematic.Lint.Tests;

internal static class RelationalDatabaseLinterTests
{
    private static IRelationalDatabaseLinter Linter { get; } = new RelationalDatabaseLinter([]);

    private static EmptyRelationalDatabase EmptyDatabase { get; } = new EmptyRelationalDatabase(IdentifierDefaults.Empty);

    [Test]
    public static void Ctor_GivenNullRules_ThrowsArgumentNullException()
    {
        Assert.That(
            () => new RelationalDatabaseLinter(null),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("rules")
        );
    }

    [Test]
    public static void AnalyseDatabase_GivenNullDatabase_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Linter.AnalyseDatabase(null),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("database")
        );
    }

    [Test]
    public static async Task AnalyseDatabase_GivenEmptyDatabase_ReturnsEmptyMessages()
    {
        var messages = await Linter.AnalyseDatabase(EmptyDatabase);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static void AnalyseTables_GivenNullTables_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Linter.AnalyseTables(null),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("tables")
        );
    }

    [Test]
    public static async Task AnalyseTables_GivenEmptyTables_ReturnsEmptyMessages()
    {
        var messages = await Linter.AnalyseTables([]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static void AnalyseViews_GivenNullViews_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Linter.AnalyseViews(null),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("views")
        );
    }

    [Test]
    public static async Task AnalyseViews_GivenEmptyViews_ReturnsEmptyMessages()
    {
        var messages = await Linter.AnalyseViews([]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static void AnalyseSequences_GivenNullSequences_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Linter.AnalyseSequences(null),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("sequences")
        );
    }

    [Test]
    public static async Task AnalyseSequences_GivenEmptySequences_ReturnsEmptyMessages()
    {
        var messages = await Linter.AnalyseSequences([]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static void AnalyseSynonyms_GivenNullSynonyms_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Linter.AnalyseSynonyms(null),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("synonyms")
        );
    }

    [Test]
    public static async Task AnalyseSynonyms_GivenEmptySynonyms_ReturnsEmptyMessages()
    {
        var messages = await Linter.AnalyseSynonyms([]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static void AnalyseRoutines_GivenNullRoutines_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Linter.AnalyseRoutines(null),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("routines")
        );
    }

    [Test]
    public static async Task AnalyseRoutines_GivenEmptyRoutines_ReturnsEmptyMessages()
    {
        var messages = await Linter.AnalyseRoutines([]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static void AnalyseSchemas_GivenNullSchemas_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Linter.AnalyseSchemas(null),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("schemas")
        );
    }

    [Test]
    public static async Task AnalyseSchemas_GivenEmptySchemas_ReturnsEmptyMessages()
    {
        var messages = await Linter.AnalyseSchemas([]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static async Task AnalyseSchemas_GivenSchemaRule_ReturnsItsMessages()
    {
        var linter = new RelationalDatabaseLinter([new FakeSchemaAndTypeRule()]);

        var messages = await linter.AnalyseSchemas([]);

        Assert.That(messages, Has.Exactly(1).Items);
    }

    [Test]
    public static void AnalyseUserDefinedTypes_GivenNullUserDefinedTypes_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Linter.AnalyseUserDefinedTypes(null),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("userDefinedTypes")
        );
    }

    [Test]
    public static async Task AnalyseUserDefinedTypes_GivenEmptyUserDefinedTypes_ReturnsEmptyMessages()
    {
        var messages = await Linter.AnalyseUserDefinedTypes([]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static async Task AnalyseUserDefinedTypes_GivenUserDefinedTypeRule_ReturnsItsMessages()
    {
        var linter = new RelationalDatabaseLinter([new FakeSchemaAndTypeRule()]);

        var messages = await linter.AnalyseUserDefinedTypes([]);

        Assert.That(messages, Has.Exactly(1).Items);
    }

    [Test]
    public static async Task AnalyseDatabase_GivenNoSchemaOrTypeRules_DoesNotLoadSchemasOrTypes()
    {
        var database = CreateMockDatabase();
        var linter = new RelationalDatabaseLinter([new FakeTableRule()]);

        await linter.AnalyseDatabase(database.Object);

        using (Assert.EnterMultipleScope())
        {
            database.Verify(static d => d.GetAllSchemas(It.IsAny<CancellationToken>()), Times.Never);
            database.Verify(static d => d.GetAllUserDefinedTypes(It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public static async Task AnalyseDatabase_GivenSchemaAndTypeRule_LoadsSchemasAndTypesAndReturnsTheirMessages()
    {
        var database = CreateMockDatabase();
        var linter = new RelationalDatabaseLinter([new FakeSchemaAndTypeRule()]);

        var messages = await linter.AnalyseDatabase(database.Object);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(messages, Has.Exactly(2).Items);
            database.Verify(static d => d.GetAllSchemas(It.IsAny<CancellationToken>()), Times.Once);
            database.Verify(static d => d.GetAllUserDefinedTypes(It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    private static Mock<IRelationalDatabase> CreateMockDatabase()
    {
        var database = new Mock<IRelationalDatabase>();
        database.Setup(static d => d.GetAllTables(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        database.Setup(static d => d.GetAllViews(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        database.Setup(static d => d.GetAllSequences(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        database.Setup(static d => d.GetAllSynonyms(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        database.Setup(static d => d.GetAllRoutines(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        database.Setup(static d => d.GetAllSchemas(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        database.Setup(static d => d.GetAllUserDefinedTypes(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        return database;
    }

    [Test]
    public static async Task Ctor_GivenRulesModifiedAfterConstruction_UsesRulesGivenAtConstruction()
    {
        var rules = new List<IRule>();
        var linter = new RelationalDatabaseLinter(rules);
        rules.Add(new FakeTableRule());

        var messages = await linter.AnalyseTables([]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static async Task Ctor_GivenLazilyEvaluatedRules_EnumeratesRulesOnce()
    {
        var rules = new EnumerationCountingRules([new FakeTableRule()]);
        var linter = new RelationalDatabaseLinter(rules);

        await linter.AnalyseDatabase(EmptyDatabase);
        await linter.AnalyseTables([]);

        Assert.That(rules.EnumerationCount, Is.EqualTo(1));
    }

    private sealed class EnumerationCountingRules(IEnumerable<IRule> rules) : IEnumerable<IRule>
    {
        public int EnumerationCount { get; private set; }

        public IEnumerator<IRule> GetEnumerator()
        {
            EnumerationCount++;
            return rules.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class FakeTableRule() : Rule("TEST_TABLE_RULE", "test table rule", RuleLevel.Warning), ITableRule
    {
        public Task<IReadOnlyCollection<IRuleMessage>> AnalyseTables(IReadOnlyCollection<IRelationalDatabaseTable> tables, CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<IRuleMessage> messages = [new RuleMessage(Id, Title, Level, "a test message")];
            return Task.FromResult(messages);
        }
    }

    private sealed class FakeSchemaAndTypeRule() : Rule("TEST_SCHEMA_RULE", "test schema rule", RuleLevel.Warning), ISchemaRule, IUserDefinedTypeRule
    {
        public Task<IReadOnlyCollection<IRuleMessage>> AnalyseSchemas(IReadOnlyCollection<IDatabaseSchema> schemas, CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<IRuleMessage> messages = [new RuleMessage(Id, Title, Level, "a schema message")];
            return Task.FromResult(messages);
        }

        public Task<IReadOnlyCollection<IRuleMessage>> AnalyseUserDefinedTypes(IReadOnlyCollection<DatabaseUserDefinedType> userDefinedTypes, CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<IRuleMessage> messages = [new RuleMessage(Id, Title, Level, "a type message")];
            return Task.FromResult(messages);
        }
    }
}
