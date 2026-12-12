using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using KamiToolKit.Data.ListItemNodes;
using KamiToolKit.Internal.Classes;
using Lumina.Excel.Sheets;

namespace KamiToolKit.Controls.Search;

/// <summary>
/// Specialization of <see cref="ItemSearchAddon"/> for currency items.
/// </summary>
public sealed class CurrencySearchAddon : ItemSearchAddon, ISearchAddon<Item> {

    /// <summary>
    /// Constructs a new <see cref="CurrencySearchAddon"/> instance.
    /// </summary>
    [SetsRequiredMembers]
    public CurrencySearchAddon() {
        InternalName = "CurrencySearch";
        Title = "CurrencySearch";
        Size = new Vector2(350.0f, 500.0f);
        AllowMultiselect = true;
        OptionsList = [
            .. IDataManager.Get().GetCurrencyItems(),
        ];
    }

    /// <inheritdoc />
    public new static Task<IReadOnlyList<Item>?> ShowAsync(CancellationToken cancellationToken = default)
        => AbstractSearchAddon<Item, LargeItemListItemNode>.ShowAsync<CurrencySearchAddon>(cancellationToken);

    /// <inheritdoc />
    public new static Task<IReadOnlyList<Item>?> ShowAsync(IEnumerable<Item> optionsList, CancellationToken cancellationToken = default)
        => AbstractSearchAddon<Item, LargeItemListItemNode>.ShowAsync<CurrencySearchAddon>(optionsList, cancellationToken);
}
