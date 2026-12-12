using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using KamiToolKit.Data.ListItemNodes;
using KamiToolKit.Internal;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.Controls.Search;

/// <summary>
/// Implementation of <see cref="AbstractSearchAddon{T,TU}"/> for use with TerritoryType lumina row entries.
/// </summary>
public sealed class TerritoryTypeSearchAddon : AbstractSearchAddon<TerritoryType, LargeTerritoryTypeListItemNode>, ISearchAddon<TerritoryType> {

    /// <summary>
    /// Constructs a new <see cref="TerritoryTypeSearchAddon"/> instance.
    /// </summary>
    [SetsRequiredMembers]
    public TerritoryTypeSearchAddon() {
        InternalName = "TerritoryTypeSearch";
        Title = "Territory Search";
        Size = new Vector2(400.0f, 600.0f);
        OptionsList = [
            .. IDataManager.Get().GetExcelSheet<TerritoryType>()
                .Where(territory => territory.RowId is not 0)
                .Where(territory => territory.LoadingImage.RowId is not 0)
                .Where(territory => territory.PlaceName.ValueNullable?.Name.ToString() is { Length: > 0 }),
        ];
    }

    /// <inheritdoc />
    public static Task<IReadOnlyList<TerritoryType>?> ShowAsync(CancellationToken cancellationToken = default)
        => AbstractSearchAddon<TerritoryType, LargeTerritoryTypeListItemNode>.ShowAsync<TerritoryTypeSearchAddon>(cancellationToken);

    /// <inheritdoc />
    public static Task<IReadOnlyList<TerritoryType>?> ShowAsync(IEnumerable<TerritoryType> optionsList, CancellationToken cancellationToken = default)
        => AbstractSearchAddon<TerritoryType, LargeTerritoryTypeListItemNode>.ShowAsync<TerritoryTypeSearchAddon>(optionsList, cancellationToken);

    /// <inheritdoc />
    protected override void OnSearchInputReceived(ReadOnlySeString searchString) {
        var searchRegex = searchString.AsRegex();

        ResultsListNode?.Options = [
            .. OptionsList.Where(option => {
                var placeName = option.PlaceName.ValueNullable?.Name.ToString();
                if (placeName is not null && searchRegex.IsMatch(placeName)) return true;

                if (option.ContentFinderCondition.RowId is not 0) {
                    var dutyName = option.ContentFinderCondition.ValueNullable?.Name.ToString();
                    if (dutyName is not null && searchRegex.IsMatch(dutyName)) return true;
                }

                return false;
            }),
        ];

        base.OnSearchInputReceived(searchString);
    }
}
