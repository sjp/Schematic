using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SJP.Schematic.Core;

namespace SJP.Schematic.Lint;

/// <summary>
/// A rule that will analyse and report potential issues with user-defined types.
/// </summary>
/// <seealso cref="IRule" />
public interface IUserDefinedTypeRule : IRule
{
    /// <summary>
    /// Analyses user-defined types.
    /// </summary>
    /// <param name="userDefinedTypes">A set of user-defined types.</param>
    /// <param name="cancellationToken">A cancellation token used to interrupt analysis.</param>
    /// <returns>A set of linting messages used for reporting. An empty set indicates no issues discovered.</returns>
    Task<IReadOnlyCollection<IRuleMessage>> AnalyseUserDefinedTypes(IReadOnlyCollection<DatabaseUserDefinedType> userDefinedTypes, CancellationToken cancellationToken = default);
}
