using LanguageExt;
using Moq;
using SJP.Schematic.Core;

namespace SJP.Schematic.Lint.Tests.Rules;

/// <summary>
/// Builds the schema objects the copy-detection rule tests need, where only the name and, for a
/// table, the kind matter.
/// </summary>
internal static class CopyNameRuleTestObjects
{
    public static IRelationalDatabaseTable CreateTable(Identifier tableName, TableKind kind = TableKind.Regular)
    {
        return new RelationalDatabaseTable(
            tableName,
            [],
            null,
            [],
            [],
            [],
            [],
            [],
            [],
            kind,
            Option<ITablePartitioning>.None,
            Option<ITableSystemVersioning>.None,
            true,
            Option<Identifier>.None
        );
    }

    public static IDatabaseView CreateView(Identifier viewName) => new DatabaseView(viewName, "select 1", []);

    public static IDatabaseSequence CreateSequence(Identifier sequenceName)
    {
        var sequence = new Mock<IDatabaseSequence>(MockBehavior.Strict);
        sequence.Setup(static s => s.Name).Returns(sequenceName);
        return sequence.Object;
    }

    public static IDatabaseSynonym CreateSynonym(Identifier synonymName) => new DatabaseSynonym(synonymName, "target");

    public static IDatabaseRoutine CreateRoutine(Identifier routineName) => new DatabaseRoutine(routineName, "create procedure test as select 1");

    public static IDatabaseSchema CreateSchema(string schemaName, bool isSystem = false)
    {
        return new DatabaseSchema(Identifier.CreateQualifiedIdentifier(schemaName), Option<string>.None, false, isSystem);
    }

    public static DatabaseUserDefinedType CreateUserDefinedType(Identifier typeName) => new DatabaseUserDefinedType.Unknown(typeName);
}
