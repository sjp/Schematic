using System;
using SJP.Schematic.Core;
using SJP.Schematic.Lint;

namespace SJP.Schematic.Reporting.Html.Lint.Rules;

internal sealed class DateStampedNameRule : Schematic.Lint.Rules.DateStampedNameRule
{
    public DateStampedNameRule(RuleLevel? level = null)
        : base(level)
    {
    }

    protected override IRuleMessage BuildMessage(Identifier objectName, string objectDescription, string dateStamp, Identifier? originalName)
    {
        ArgumentNullException.ThrowIfNull(objectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(objectDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(dateStamp);

        var original = originalName != null
            ? $" It appears to be a copy of the {objectDescription} {originalName.ToVisibleName()}."
            : string.Empty;
        var messageText = $"The {objectDescription} {objectName.ToVisibleName()} has a name containing '{dateStamp}', which looks like a date stamp and suggests a point-in-time copy.{original} Consider removing it if it is no longer needed.";
        return new RuleMessage(RuleId, RuleTitle, Level, messageText, objectName);
    }
}
