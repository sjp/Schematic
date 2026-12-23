using System.Linq;
using System.Threading.Tasks;
using LanguageExt;
using NUnit.Framework;
using SJP.Schematic.Core;
using SJP.Schematic.Reporting.Html.Lint.Rules;

namespace SJP.Schematic.Reporting.Tests.Html.Lint.Rules;

internal static class DateStampedNameRuleTests
{
    private static IRelationalDatabaseTable CreateTable(Identifier tableName)
    {
        return new RelationalDatabaseTable(tableName, [], null, [], [], [], [], [], []);
    }

    private static IDatabaseSchema CreateSchema(string schemaName)
    {
        return new DatabaseSchema(Identifier.CreateQualifiedIdentifier(schemaName), Option<string>.None, false, false);
    }

    [Test]
    public static async Task AnalyseTables_GivenDateStampedTableWithOriginal_UsesVisibleNames()
    {
        var rule = new DateStampedNameRule();
        var original = Identifier.CreateQualifiedIdentifier("dbo", "orders");
        var copy = Identifier.CreateQualifiedIdentifier("dbo", "orders_20240115");

        var messages = await rule.AnalyseTables([CreateTable(original), CreateTable(copy)]);

        Assert.That(
            messages.Single().Message,
            Is.EqualTo("The table dbo.orders_20240115 has a name containing '20240115', which looks like a date stamp and suggests a point-in-time copy. It appears to be a copy of the table dbo.orders. Consider removing it if it is no longer needed.")
        );
    }

    [Test]
    public static async Task AnalyseSchemas_GivenDateStampedSchema_UsesVisibleName()
    {
        var rule = new DateStampedNameRule();

        var messages = await rule.AnalyseSchemas([CreateSchema("import_2024_01")]);

        Assert.That(
            messages.Single().Message,
            Is.EqualTo("The schema import_2024_01 has a name containing '2024_01', which looks like a date stamp and suggests a point-in-time copy. Consider removing it if it is no longer needed.")
        );
    }
}
