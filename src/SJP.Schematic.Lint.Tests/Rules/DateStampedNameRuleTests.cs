using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using SJP.Schematic.Core;
using SJP.Schematic.Lint.Rules;
using static SJP.Schematic.Lint.Tests.Rules.CopyNameRuleTestObjects;

namespace SJP.Schematic.Lint.Tests.Rules;

internal static class DateStampedNameRuleTests
{
    private static Identifier Name(string localName) => Identifier.CreateQualifiedIdentifier("dbo", localName);

    [Test]
    public static void Ctor_GivenInvalidLevel_ThrowsArgumentException()
    {
        const RuleLevel level = (RuleLevel)999;
        Assert.That(() => new DateStampedNameRule(level), Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("level"));
    }

    [Test]
    public static void Ctor_GivenNoLevel_UsesDefaultLevel()
    {
        var rule = new DateStampedNameRule();

        Assert.That(rule.Level, Is.EqualTo(DateStampedNameRule.DefaultLevel));
    }

    [Test]
    public static void AnalyseTables_GivenNullTables_ThrowsArgumentNullException()
    {
        var rule = new DateStampedNameRule();

        Assert.That(() => rule.AnalyseTables(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("tables"));
    }

    [Test]
    public static void AnalyseViews_GivenNullViews_ThrowsArgumentNullException()
    {
        var rule = new DateStampedNameRule();

        Assert.That(() => rule.AnalyseViews(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("views"));
    }

    [Test]
    public static void AnalyseSequences_GivenNullSequences_ThrowsArgumentNullException()
    {
        var rule = new DateStampedNameRule();

        Assert.That(() => rule.AnalyseSequences(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("sequences"));
    }

    [Test]
    public static void AnalyseSynonyms_GivenNullSynonyms_ThrowsArgumentNullException()
    {
        var rule = new DateStampedNameRule();

        Assert.That(() => rule.AnalyseSynonyms(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("synonyms"));
    }

    [Test]
    public static void AnalyseRoutines_GivenNullRoutines_ThrowsArgumentNullException()
    {
        var rule = new DateStampedNameRule();

        Assert.That(() => rule.AnalyseRoutines(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("routines"));
    }

    [Test]
    public static void AnalyseSchemas_GivenNullSchemas_ThrowsArgumentNullException()
    {
        var rule = new DateStampedNameRule();

        Assert.That(() => rule.AnalyseSchemas(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("schemas"));
    }

    [Test]
    public static void AnalyseUserDefinedTypes_GivenNullUserDefinedTypes_ThrowsArgumentNullException()
    {
        var rule = new DateStampedNameRule();

        Assert.That(() => rule.AnalyseUserDefinedTypes(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("userDefinedTypes"));
    }

    [Test]
    public static async Task AnalyseTables_GivenTablesWithoutDates_ReturnsNoMessages()
    {
        var rule = new DateStampedNameRule();
        var tables = new[] { CreateTable(Name("orders")), CreateTable(Name("sales_2023")), CreateTable(Name("iso_3166")) };

        var messages = await rule.AnalyseTables(tables);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static async Task AnalyseTables_GivenDateStampedTableWithOriginal_ReportsDateAndOriginal()
    {
        var rule = new DateStampedNameRule();
        var original = Name("orders");
        var copy = Name("orders_2024_01_15");

        var messages = await rule.AnalyseTables([CreateTable(original), CreateTable(copy)]);

        var expected = $"The table {copy} has a name containing '2024_01_15', which looks like a date stamp and suggests a point-in-time copy. It appears to be a copy of the table {original}. Consider removing it if it is no longer needed.";
        using (Assert.EnterMultipleScope())
        {
            Assert.That(messages, Has.Exactly(1).Items);
            Assert.That(messages.Single().RuleId, Is.EqualTo("SCHEMATIC0044"));
            Assert.That(messages.Single().Level, Is.EqualTo(RuleLevel.Warning));
            Assert.That(messages.Single().Message, Is.EqualTo(expected));
        }
    }

    [Test]
    public static async Task AnalyseTables_GivenDateStampedTableWithoutOriginal_ReportsDateOnly()
    {
        var rule = new DateStampedNameRule();
        var copy = Name("import_20240115");

        var messages = await rule.AnalyseTables([CreateTable(copy)]);

        var expected = $"The table {copy} has a name containing '20240115', which looks like a date stamp and suggests a point-in-time copy. Consider removing it if it is no longer needed.";
        Assert.That(messages.Select(static m => m.Message), Is.EqualTo(new[] { expected }));
    }

    [Test]
    public static async Task AnalyseTables_GivenMarkedAndDateStampedTable_FindsOriginalPastBoth()
    {
        var rule = new DateStampedNameRule();
        var original = Name("orders");

        var messages = await rule.AnalyseTables([CreateTable(original), CreateTable(Name("orders_bak_20240115"))]);

        Assert.That(messages.Single().Message, Does.Contain($"copy of the table {original}"));
    }

    [TestCase(TableKind.Partition)]
    [TestCase(TableKind.History)]
    [TestCase(TableKind.Temporary)]
    public static async Task AnalyseTables_GivenDateStampedTableOfDeliberateKind_ReturnsNoMessages(TableKind kind)
    {
        var rule = new DateStampedNameRule();

        var messages = await rule.AnalyseTables([CreateTable(Name("orders"), TableKind.PartitionParent), CreateTable(Name("orders_2024_01"), kind)]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static async Task AnalyseViews_GivenDateStampedView_ReportsView()
    {
        var rule = new DateStampedNameRule();

        var messages = await rule.AnalyseViews([CreateView(Name("v_orders_jan2024"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The view ").And.Contain("'jan2024'"));
    }

    [Test]
    public static async Task AnalyseSequences_GivenDateStampedSequence_ReportsSequence()
    {
        var rule = new DateStampedNameRule();

        var messages = await rule.AnalyseSequences([CreateSequence(Name("order_seq_20240115"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The sequence "));
    }

    [Test]
    public static async Task AnalyseSynonyms_GivenDateStampedSynonym_ReportsSynonym()
    {
        var rule = new DateStampedNameRule();

        var messages = await rule.AnalyseSynonyms([CreateSynonym(Name("orders_20240115"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The synonym "));
    }

    [Test]
    public static async Task AnalyseRoutines_GivenDateStampedRoutine_ReportsRoutine()
    {
        var rule = new DateStampedNameRule();

        var messages = await rule.AnalyseRoutines([CreateRoutine(Name("calc_totals_20240115"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The routine "));
    }

    [Test]
    public static async Task AnalyseSchemas_GivenDateStampedSchema_ReportsSchema()
    {
        var rule = new DateStampedNameRule();

        var messages = await rule.AnalyseSchemas([CreateSchema("sales"), CreateSchema("sales_20240115")]);

        Assert.That(messages.Single().Message, Does.StartWith("The schema ").And.Contain("copy of the schema"));
    }

    [Test]
    public static async Task AnalyseUserDefinedTypes_GivenDateStampedType_ReportsType()
    {
        var rule = new DateStampedNameRule();

        var messages = await rule.AnalyseUserDefinedTypes([CreateUserDefinedType(Name("status_20240115"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The user-defined type "));
    }
}
