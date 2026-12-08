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
/// Specialization of ItemSearchAddon for Currency Items.
/// </summary>
public sealed class CurrencySearchAddon : ItemSearchAddon, ISearchAddon<Item> {

    /// <inheritdoc />
    public new static Task<IReadOnlyList<Item>?> ShowAsync(CancellationToken cancellationToken = default)
        => AbstractSearchAddon<Item, ItemListItemNode>.ShowAsync<CurrencySearchAddon>(cancellationToken);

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
}
