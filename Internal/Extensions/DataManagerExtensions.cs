using System.Collections.Generic;
using System.Linq;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace KamiToolKit.Internal.Extensions;

/// <summary>
/// Extension methods for <see cref="IDataManager"/>.
/// </summary>
internal static class DataManagerExtensions {
    extension(IDataManager dataManager) {

        /// <summary>
        /// Gets all currently available currency items.
        /// </summary>
        /// <returns></returns>
        public IEnumerable<Item> GetCurrencyItems() {
            var obsoleteTomes = dataManager.GetObsoleteTomestones().ToHashSet(EqualityComparer<Item>.Create(
                (x, y) => x.RowId == y.RowId,
                obj => obj.RowId.GetHashCode()
            ));

            return dataManager.GetExcelSheet<Item>()
                .Where(item => item is { Name.IsEmpty: false, ItemUICategory.RowId: 100 } or { RowId: >= 1 and < 100, Name.IsEmpty: false })
                .Where(item => !obsoleteTomes.Contains(item));
        }

        private IEnumerable<Item> GetObsoleteTomestones()
            => dataManager.GetExcelSheet<TomestonesItem>()
                .Where(item => item.Tomestones.RowId is 0)
                .Select(item => item.Item.Value);
    }
}
