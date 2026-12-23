using System.Linq;
using System.Threading.Tasks;
using LanguageExt;
using NUnit.Framework;
using SJP.Schematic.Core;
using SJP.Schematic.Reporting.Html.Lint.Rules;

namespace SJP.Schematic.Reporting.Tests.Html.Lint.Rules;

internal static class BackupOrTemporaryNameRuleTests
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
    public static async Task AnalyseTables_GivenMarkedTableWithOriginal_UsesVisibleNames()
    {
        var rule = new BackupOrTemporaryNameRule();
        var original = Identifier.CreateQualifiedIdentifier("dbo", "orders");
        var copy = Identifier.CreateQualifiedIdentifier("dbo", "orders_bak");

        var messages = await rule.AnalyseTables([CreateTable(original), CreateTable(copy)]);

        Assert.That(
            messages.Single().Message,
            Is.EqualTo("The table dbo.orders_bak has a name containing 'bak', which suggests a backup, temporary or obsolete copy. It appears to be a copy of the table dbo.orders. Consider removing it if it is no longer needed.")
        );
    }

    [Test]
    public static async Task AnalyseSchemas_GivenMarkedSchema_UsesVisibleName()
    {
        var rule = new BackupOrTemporaryNameRule();

        var messages = await rule.AnalyseSchemas([CreateSchema("scratch")]);

        Assert.That(
            messages.Single().Message,
            Is.EqualTo("The schema scratch has a name containing 'scratch', which suggests a backup, temporary or obsolete copy. Consider removing it if it is no longer needed.")
        );
    }
}
