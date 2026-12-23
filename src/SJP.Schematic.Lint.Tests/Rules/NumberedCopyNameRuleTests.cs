using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using SJP.Schematic.Core;
using SJP.Schematic.Lint.Rules;
using static SJP.Schematic.Lint.Tests.Rules.CopyNameRuleTestObjects;

namespace SJP.Schematic.Lint.Tests.Rules;

internal static class NumberedCopyNameRuleTests
{
    private static Identifier Name(string localName) => Identifier.CreateQualifiedIdentifier("dbo", localName);

    [Test]
    public static void Ctor_GivenInvalidLevel_ThrowsArgumentException()
    {
        const RuleLevel level = (RuleLevel)999;
        Assert.That(() => new NumberedCopyNameRule(level), Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("level"));
    }

    [Test]
    public static void Ctor_GivenNoLevel_UsesDefaultLevel()
    {
        var rule = new NumberedCopyNameRule();

        Assert.That(rule.Level, Is.EqualTo(NumberedCopyNameRule.DefaultLevel));
    }

    [Test]
    public static void AnalyseTables_GivenNullTables_ThrowsArgumentNullException()
    {
        var rule = new NumberedCopyNameRule();

        Assert.That(() => rule.AnalyseTables(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("tables"));
    }

    [Test]
    public static void AnalyseViews_GivenNullViews_ThrowsArgumentNullException()
    {
        var rule = new NumberedCopyNameRule();

        Assert.That(() => rule.AnalyseViews(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("views"));
    }

    [Test]
    public static void AnalyseSequences_GivenNullSequences_ThrowsArgumentNullException()
    {
        var rule = new NumberedCopyNameRule();

        Assert.That(() => rule.AnalyseSequences(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("sequences"));
    }

    [Test]
    public static void AnalyseSynonyms_GivenNullSynonyms_ThrowsArgumentNullException()
    {
        var rule = new NumberedCopyNameRule();

        Assert.That(() => rule.AnalyseSynonyms(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("synonyms"));
    }

    [Test]
    public static void AnalyseRoutines_GivenNullRoutines_ThrowsArgumentNullException()
    {
        var rule = new NumberedCopyNameRule();

        Assert.That(() => rule.AnalyseRoutines(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("routines"));
    }

    [Test]
    public static void AnalyseSchemas_GivenNullSchemas_ThrowsArgumentNullException()
    {
        var rule = new NumberedCopyNameRule();

        Assert.That(() => rule.AnalyseSchemas(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("schemas"));
    }

    [Test]
    public static void AnalyseUserDefinedTypes_GivenNullUserDefinedTypes_ThrowsArgumentNullException()
    {
        var rule = new NumberedCopyNameRule();

        Assert.That(() => rule.AnalyseUserDefinedTypes(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("userDefinedTypes"));
    }

    [Test]
    public static async Task AnalyseTables_GivenNumberedTableWithoutOriginal_ReturnsNoMessages()
    {
        var rule = new NumberedCopyNameRule();
        var tables = new[] { CreateTable(Name("ipv4_ranges")), CreateTable(Name("address2")), CreateTable(Name("oauth2_tokens")) };

        var messages = await rule.AnalyseTables(tables);

        Assert.That(messages, Is.Empty);
    }

    [TestCase("orders2")]
    [TestCase("Orders_2")]
    [TestCase("orders_v2")]
    [TestCase("orders_2023")]
    public static async Task AnalyseTables_GivenNumberedTableWithOriginal_ReportsCopyAndOriginal(string copyName)
    {
        var rule = new NumberedCopyNameRule();
        var original = Name("orders");
        var copy = Name(copyName);

        var messages = await rule.AnalyseTables([CreateTable(original), CreateTable(copy)]);

        var expected = $"The table {copy} has the same name as the table {original} apart from a trailing number, which suggests a copy. Consider removing it if it is no longer needed.";
        using (Assert.EnterMultipleScope())
        {
            Assert.That(messages, Has.Exactly(1).Items);
            Assert.That(messages.Single().RuleId, Is.EqualTo("SCHEMATIC0045"));
            Assert.That(messages.Single().Level, Is.EqualTo(RuleLevel.Warning));
            Assert.That(messages.Single().Message, Is.EqualTo(expected));
        }
    }

    [Test]
    public static async Task AnalyseTables_GivenDateStampedTableWithOriginal_LeavesItToTheDateRule()
    {
        var rule = new NumberedCopyNameRule();

        var messages = await rule.AnalyseTables([CreateTable(Name("orders")), CreateTable(Name("orders_20240115"))]);

        Assert.That(messages, Is.Empty);
    }

    [TestCase(TableKind.Partition)]
    [TestCase(TableKind.History)]
    [TestCase(TableKind.Temporary)]
    public static async Task AnalyseTables_GivenNumberedTableOfDeliberateKind_ReturnsNoMessages(TableKind kind)
    {
        var rule = new NumberedCopyNameRule();

        var messages = await rule.AnalyseTables([CreateTable(Name("orders"), TableKind.PartitionParent), CreateTable(Name("orders_1"), kind)]);

        Assert.That(messages, Is.Empty);
    }

    [Test]
    public static async Task AnalyseTables_GivenOriginalThatIsAPartitionParent_StillReportsCopy()
    {
        var rule = new NumberedCopyNameRule();

        var messages = await rule.AnalyseTables([CreateTable(Name("orders"), TableKind.PartitionParent), CreateTable(Name("orders2"))]);

        Assert.That(messages, Has.Exactly(1).Items);
    }

    [Test]
    public static async Task AnalyseViews_GivenNumberedView_ReportsView()
    {
        var rule = new NumberedCopyNameRule();

        var messages = await rule.AnalyseViews([CreateView(Name("v_orders")), CreateView(Name("v_orders2"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The view ").And.Contain("as the view "));
    }

    [Test]
    public static async Task AnalyseSequences_GivenNumberedSequence_ReportsSequence()
    {
        var rule = new NumberedCopyNameRule();

        var messages = await rule.AnalyseSequences([CreateSequence(Name("order_seq")), CreateSequence(Name("order_seq2"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The sequence "));
    }

    [Test]
    public static async Task AnalyseSynonyms_GivenNumberedSynonym_ReportsSynonym()
    {
        var rule = new NumberedCopyNameRule();

        var messages = await rule.AnalyseSynonyms([CreateSynonym(Name("orders")), CreateSynonym(Name("orders_2"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The synonym "));
    }

    [Test]
    public static async Task AnalyseRoutines_GivenNumberedRoutine_ReportsRoutine()
    {
        var rule = new NumberedCopyNameRule();

        var messages = await rule.AnalyseRoutines([CreateRoutine(Name("calc_totals")), CreateRoutine(Name("calc_totals_v2"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The routine "));
    }

    [Test]
    public static async Task AnalyseSchemas_GivenNumberedSchema_ReportsSchema()
    {
        var rule = new NumberedCopyNameRule();

        var messages = await rule.AnalyseSchemas([CreateSchema("sales"), CreateSchema("sales2")]);

        Assert.That(messages.Single().Message, Does.StartWith("The schema "));
    }

    [Test]
    public static async Task AnalyseUserDefinedTypes_GivenNumberedType_ReportsType()
    {
        var rule = new NumberedCopyNameRule();

        var messages = await rule.AnalyseUserDefinedTypes([CreateUserDefinedType(Name("status")), CreateUserDefinedType(Name("status2"))]);

        Assert.That(messages.Single().Message, Does.StartWith("The user-defined type "));
    }
}
