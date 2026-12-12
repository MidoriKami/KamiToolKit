using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KamiToolKit.Data.ListItemNodes;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.Controls.Search;

/// <summary>
/// Specialization of <see cref="AbstractSearchAddon{T,TU}"/> that implements the results
/// with icons and item information.
/// </summary>
public class ItemSearchAddon : AbstractSearchAddon<Item, LargeItemListItemNode>, ISearchAddon<Item> {

    /// <summary>
    /// Constructs a new <see cref="ItemSearchAddon"/> instance.
    /// </summary>
    [SetsRequiredMembers]
    public ItemSearchAddon() {
        InternalName = "ItemSearch";
        Title = "Item Search";
    }

    /// <inheritdoc />
    public static Task<IReadOnlyList<Item>?> ShowAsync(CancellationToken cancellationToken = default)
        => AbstractSearchAddon<Item, LargeItemListItemNode>.ShowAsync<ItemSearchAddon>(cancellationToken);

    /// <inheritdoc />
    public static Task<IReadOnlyList<Item>?> ShowAsync(IEnumerable<Item> optionsList, CancellationToken cancellationToken = default)
        => AbstractSearchAddon<Item, LargeItemListItemNode>.ShowAsync<ItemSearchAddon>(optionsList, cancellationToken);

    /// <inheritdoc />
    protected override void OnSearchInputReceived(ReadOnlySeString searchString) {
        var searchRegex = searchString.AsRegex();

        ResultsListNode?.Options = [
            .. OptionsList.Where(option => {
                if (searchRegex.IsMatch(option.Name.ToString())) return true;

                var uiCategory = option.ItemUICategory.ValueNullable;
                if (uiCategory is not null && searchRegex.IsMatch(uiCategory.Value.Name.ToString())) return true;

                return false;
            }),
        ];

        base.OnSearchInputReceived(searchString);
    }
}
