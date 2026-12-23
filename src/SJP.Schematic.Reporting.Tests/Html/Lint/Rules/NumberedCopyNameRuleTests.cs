using System.Linq;
using System.Threading.Tasks;
using LanguageExt;
using NUnit.Framework;
using SJP.Schematic.Core;
using SJP.Schematic.Reporting.Html.Lint.Rules;

namespace SJP.Schematic.Reporting.Tests.Html.Lint.Rules;

internal static class NumberedCopyNameRuleTests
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
    public static async Task AnalyseTables_GivenNumberedTableWithOriginal_UsesVisibleNames()
    {
        var rule = new NumberedCopyNameRule();
        var original = Identifier.CreateQualifiedIdentifier("dbo", "orders");
        var copy = Identifier.CreateQualifiedIdentifier("dbo", "orders2");

        var messages = await rule.AnalyseTables([CreateTable(original), CreateTable(copy)]);

        Assert.That(
            messages.Single().Message,
            Is.EqualTo("The table dbo.orders2 has the same name as the table dbo.orders apart from a trailing number, which suggests a copy. Consider removing it if it is no longer needed.")
        );
    }

    [Test]
    public static async Task AnalyseSchemas_GivenNumberedSchemaWithOriginal_UsesVisibleNames()
    {
        var rule = new NumberedCopyNameRule();

        var messages = await rule.AnalyseSchemas([CreateSchema("sales"), CreateSchema("sales_2")]);

        Assert.That(
            messages.Single().Message,
            Is.EqualTo("The schema sales_2 has the same name as the schema sales apart from a trailing number, which suggests a copy. Consider removing it if it is no longer needed.")
        );
    }
}
