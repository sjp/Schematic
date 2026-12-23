using System;
using SJP.Schematic.Core;
using SJP.Schematic.Lint;

namespace SJP.Schematic.Reporting.Html.Lint.Rules;

internal sealed class BackupOrTemporaryNameRule : Schematic.Lint.Rules.BackupOrTemporaryNameRule
{
    public BackupOrTemporaryNameRule(RuleLevel? level = null)
        : base(level)
    {
    }

    protected override IRuleMessage BuildMessage(Identifier objectName, string objectDescription, string marker, Identifier? originalName)
    {
        ArgumentNullException.ThrowIfNull(objectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(marker);

        var original = originalName != null
            ? $" It appears to be a copy of the {objectDescription} {originalName.ToVisibleName()}."
            : string.Empty;
        var messageText = $"The {objectDescription} {objectName.ToVisibleName()} has a name containing '{marker}', which suggests a backup, temporary or obsolete copy.{original} Consider removing it if it is no longer needed.";
        return new RuleMessage(RuleId, RuleTitle, Level, messageText, objectName);
    }
}
