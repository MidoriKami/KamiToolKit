using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KamiToolKit.Data.ListItemNodes;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.Controls.Search;

/// <summary>
/// Specialization of <see cref="AbstractSearchAddon{T,TU}"/> that implements the results as a simple string.
/// </summary>
public sealed class StringSearchAddon : AbstractSearchAddon<string, StringListItemNode>, ISearchAddon<string> {

    /// <summary>
    /// Constructs a new <see cref="StringSearchAddon"/> instance.
    /// </summary>
    [SetsRequiredMembers]
    public StringSearchAddon() {
        InternalName = "StringSearch";
        Title = "String Search";
    }

    /// <inheritdoc />
    public static Task<IReadOnlyList<string>?> ShowAsync(CancellationToken cancellationToken = default)
        => AbstractSearchAddon<string, StringListItemNode>.ShowAsync<StringSearchAddon>(cancellationToken);

    /// <inheritdoc />
    public static Task<IReadOnlyList<string>?> ShowAsync(IEnumerable<string> optionsList, CancellationToken cancellationToken = default)
        => AbstractSearchAddon<string, StringListItemNode>.ShowAsync<StringSearchAddon>(optionsList, cancellationToken);

    /// <inheritdoc />
    protected override void OnSearchInputReceived(ReadOnlySeString searchString) {
        var searchRegex = searchString.AsRegex();

        ResultsListNode?.Options = [
            .. OptionsList.Where(option => searchRegex.IsMatch(option)),
        ];

        base.OnSearchInputReceived(searchString);
    }
}
