using System.Numerics;
using Dalamud.Plugin.Services;
using KamiToolKit.Internal.Classes;

namespace KamiToolKit.Controls.Search;

/// <summary>
/// Specialization of ItemSearchAddon for Currency Items.
/// </summary>
public sealed class CurrencySearchAddon : ItemSearchAddon {

    /// <summary>
    /// Constructs a new <see cref="CurrencySearchAddon"/> instance.
    /// </summary>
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
