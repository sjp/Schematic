using System;
using SJP.Schematic.Core;
using SJP.Schematic.Lint;

namespace SJP.Schematic.Reporting.Html.Lint.Rules;

internal sealed class NumberedCopyNameRule : Schematic.Lint.Rules.NumberedCopyNameRule
{
    public NumberedCopyNameRule(RuleLevel? level = null)
        : base(level)
    {
    }

    protected override IRuleMessage BuildMessage(Identifier objectName, string objectDescription, Identifier originalName)
    {
        ArgumentNullException.ThrowIfNull(objectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectDescription);
        ArgumentNullException.ThrowIfNull(originalName);

        var messageText = $"The {objectDescription} {objectName.ToVisibleName()} has the same name as the {objectDescription} {originalName.ToVisibleName()} apart from a trailing number, which suggests a copy. Consider removing it if it is no longer needed.";
        return new RuleMessage(RuleId, RuleTitle, Level, messageText, objectName);
    }
}
