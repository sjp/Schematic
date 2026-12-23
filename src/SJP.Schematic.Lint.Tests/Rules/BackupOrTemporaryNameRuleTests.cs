using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using SJP.Schematic.Core;
using SJP.Schematic.Lint.Rules;
using static SJP.Schematic.Lint.Tests.Rules.CopyNameRuleTestObjects;

namespace SJP.Schematic.Lint.Tests.Rules;

internal static class BackupOrTemporaryNameRuleTests
{
    private static Identifier Name(string localName) => Identifier.CreateQualifiedIdentifier("dbo", localName);

    [Test]
    public static void Ctor_GivenInvalidLevel_ThrowsArgumentException()
    {
        const RuleLevel level = (RuleLevel)999;
        Assert.That(() => new BackupOrTemporaryNameRule(level), Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("level"));
    }

    [Test]
    public static void Ctor_GivenNoLevel_UsesDefaultLevel()
    {
        var rule = new BackupOrTemporaryNameRule();

        Assert.That(rule.Level, Is.EqualTo(BackupOrTemporaryNameRule.DefaultLevel));
    }

    [Test]
    public static void AnalyseTables_GivenNullTables_ThrowsArgumentNullException()
    {
        var rule = new BackupOrTemporaryNameRule();

        Assert.That(() => rule.AnalyseTables(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("tables"));
    }

    [Test]
    public static void AnalyseViews_GivenNullViews_ThrowsArgumentNullException()
    {
        var rule = new BackupOrTemporaryNameRule();

        Assert.That(() => rule.AnalyseViews(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("views"));
    }

    [Test]
    public static void AnalyseSequences_GivenNullSequences_ThrowsArgumentNullException()
    {
        var rule = new BackupOrTemporaryNameRule();

        Assert.That(() => rule.AnalyseSequences(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("sequences"));
    }

    [Test]
    public static void AnalyseSynonyms_GivenNullSynonyms_ThrowsArgumentNullException()
    {
        var rule = new BackupOrTemporaryNameRule();

        Assert.That(() => rule.AnalyseSynonyms(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("synonyms"));
    }

    [Test]
    public static void AnalyseRoutines_GivenNullRoutines_ThrowsArgumentNullException()
    {
        var rule = new BackupOrTemporaryNameRule();

        Assert.That(() => rule.AnalyseRoutines(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("routines"));
    }

    [Test]
    public static void AnalyseSchemas_GivenNullSchemas_ThrowsArgumentNullException()
    {
        var rule = new BackupOrTemporaryNameRule();

        Assert.That(() => rule.AnalyseSchemas(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("schemas"));
    }

    [Test]
    public static void AnalyseUserDefinedTypes_GivenNullUserDefinedTypes_ThrowsArgumentNullException()
    {
        var rule = new BackupOrTemporaryNameRule();

        Assert.That(() => rule.AnalyseUserDefinedTypes(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("userDefinedTypes"));
    }

    [Test]
    public static async Task AnalyseTables_GivenTablesWithoutMarkers_ReturnsNoMessages()
    {
        var rule = new BackupOrTemporaryNameRule();
        var tables = new[] { CreateTable(Name("orders")), CreateTable(Name("temperature_readings")), CreateTable(Name("email_templates")) };

        var messages = await rule.AnalyseTables(tables);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static async Task AnalyseTables_GivenMarkedTableWithOriginal_ReportsMarkerAndOriginal()
    {
        var rule = new BackupOrTemporaryNameRule();
        var original = Name("orders");
        var copy = Name("orders_bak");

        var messages = await rule.AnalyseTables([CreateTable(original), CreateTable(copy)]);

        var expected = $"The table {copy} has a name containing 'bak', which suggests a backup, temporary or obsolete copy. It appears to be a copy of the table {original}. Consider removing it if it is no longer needed.";
        using (Assert.EnterMultipleScope())
        {
            Assert.That(messages, Has.Exactly(1).Items);
            Assert.That(messages.Single().RuleId, Is.EqualTo("SCHEMATIC0043"));
            Assert.That(messages.Single().Level, Is.EqualTo(RuleLevel.Warning));
            Assert.That(messages.Single().Message, Is.EqualTo(expected));
            Assert.That(messages.Single().ObjectName, Is.EqualTo(LanguageExt.Option<Identifier>.Some(copy)));
        }
    }

    [Test]
    public static async Task AnalyseTables_GivenMarkedTableWithoutOriginal_ReportsMarkerOnly()
    {
        var rule = new BackupOrTemporaryNameRule();
        var copy = Name("tmp_import");

        var messages = await rule.AnalyseTables([CreateTable(copy)]);

        var expected = $"The table {copy} has a name containing 'tmp', which suggests a backup, temporary or obsolete copy. Consider removing it if it is no longer needed.";
        Assert.That(messages.Select(static m => m.Message), Is.EqualTo(new[] { expected }));
    }

    [TestCase(TableKind.Partition)]
    [TestCase(TableKind.History)]
    [TestCase(TableKind.Temporary)]
    public static async Task AnalyseTables_GivenMarkedTableOfDeliberateKind_ReturnsNoMessages(TableKind kind)
    {
        var rule = new BackupOrTemporaryNameRule();

        var messages = await rule.AnalyseTables([CreateTable(Name("orders_old"), kind)]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static async Task AnalyseTables_GivenSeveralMarkedTables_ReportsInNameOrder()
    {
        var rule = new BackupOrTemporaryNameRule();
        var tables = new[] { CreateTable(Name("zz_orders")), CreateTable(Name("customers_old")), CreateTable(Name("orders_bak")) };

        var messages = await rule.AnalyseTables(tables);

        Assert.That(
            messages.Select(static m => m.ObjectName.MatchUnsafe(static n => n.LocalName, () => null)),
            Is.EqualTo(new[] { "customers_old", "orders_bak", "zz_orders" })
        );
    }

    [Test]
    public static async Task AnalyseViews_GivenMarkedView_ReportsView()
    {
        var rule = new BackupOrTemporaryNameRule();
        var view = Name("v_orders_old");

        var messages = await rule.AnalyseViews([CreateView(Name("v_orders")), CreateView(view)]);

        Assert.That(messages.Single().Message, Does.StartWith($"The view {view} has a name containing 'old'").And.Contain($"copy of the view {Name("v_orders")}"));
    }

    [Test]
    public static async Task AnalyseSequences_GivenMarkedSequence_ReportsSequence()
    {
        var rule = new BackupOrTemporaryNameRule();

        var messages = await rule.AnalyseSequences([CreateSequence(Name("order_seq_bkp"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The sequence "));
    }

    [Test]
    public static async Task AnalyseSynonyms_GivenMarkedSynonym_ReportsSynonym()
    {
        var rule = new BackupOrTemporaryNameRule();

        var messages = await rule.AnalyseSynonyms([CreateSynonym(Name("orders_temp"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The synonym "));
    }

    [Test]
    public static async Task AnalyseRoutines_GivenRoutinesActingOnMarkedThings_ReturnsNoMessages()
    {
        var rule = new BackupOrTemporaryNameRule();
        var routines = new[] { CreateRoutine(Name("backup_database")), CreateRoutine(Name("purge_old_rows")), CreateRoutine(Name("create_temp_tables")) };

        var messages = await rule.AnalyseRoutines(routines);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static async Task AnalyseRoutines_GivenMarkedRoutine_ReportsRoutine()
    {
        var rule = new BackupOrTemporaryNameRule();
        var original = Name("calc_totals");
        var copy = Name("calc_totals_old");

        var messages = await rule.AnalyseRoutines([CreateRoutine(original), CreateRoutine(copy)]);

        Assert.That(messages.Single().Message, Does.StartWith($"The routine {copy} has a name containing 'old'").And.Contain($"copy of the routine {original}"));
    }

    [Test]
    public static async Task AnalyseSchemas_GivenMarkedSchema_ReportsSchema()
    {
        var rule = new BackupOrTemporaryNameRule();
        var schema = CreateSchema("backup");

        var messages = await rule.AnalyseSchemas([CreateSchema("dbo"), schema]);

        Assert.That(messages.Single().Message, Does.StartWith($"The schema {schema.Name} has a name containing 'backup'"));
    }

    [Test]
    public static async Task AnalyseSchemas_GivenMarkedSystemSchema_ReturnsNoMessages()
    {
        var rule = new BackupOrTemporaryNameRule();

        var messages = await rule.AnalyseSchemas([CreateSchema("pg_temp_3", isSystem: true)]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static async Task AnalyseUserDefinedTypes_GivenMarkedType_ReportsType()
    {
        var rule = new BackupOrTemporaryNameRule();

        var messages = await rule.AnalyseUserDefinedTypes([CreateUserDefinedType(Name("status_old")), CreateUserDefinedType(Name("status"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The user-defined type ").And.Contain("copy of the user-defined type"));
    }
}
