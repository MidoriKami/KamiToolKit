using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KamiToolKit.Controls.Search;

/// <summary>
/// Interface representing a search addon that can be shown asynchronously.
/// </summary>
/// <typeparam name="T">The type of the options returned by the search addon.</typeparam>
public interface ISearchAddon<T> {

    /// <summary>
    /// Creates and shows a search addon.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the search operation.</param>
    /// <returns>The confirmed options, or <see langword="null"/> if the user cancels or closes the addon.</returns>
    abstract static Task<IReadOnlyList<T>?> ShowAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates and shows a search addon with the specified options.
    /// </summary>
    /// <param name="optionsList">Options to display in the search addon.</param>
    /// <param name="cancellationToken">Token used to cancel the search operation.</param>
    /// <returns>The confirmed options, or <see langword="null"/> if the user cancels or closes the addon.</returns>
    abstract static Task<IReadOnlyList<T>?> ShowAsync(IEnumerable<T> optionsList, CancellationToken cancellationToken = default);
}
