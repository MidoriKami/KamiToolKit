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
/// Implementation of <see cref="AbstractSearchAddon{T,TU}"/> to implement a ClassJob search.
/// </summary>
public sealed class ClassJobSearchAddon : AbstractSearchAddon<ClassJob, LargeClassJobListItemNode>, ISearchAddon<ClassJob> {

    /// <summary>
    /// Constructs a new <see cref="ClassJobSearchAddon"/> instance.
    /// </summary>
    [SetsRequiredMembers]
    public ClassJobSearchAddon() {
        InternalName = "ClassJobSearch";
        Title = "Class Job Search";
    }

    /// <inheritdoc />
    public static Task<IReadOnlyList<ClassJob>?> ShowAsync(CancellationToken cancellationToken = default)
        => AbstractSearchAddon<ClassJob, LargeClassJobListItemNode>.ShowAsync<ClassJobSearchAddon>(cancellationToken);

    /// <inheritdoc />
    public static Task<IReadOnlyList<ClassJob>?> ShowAsync(IEnumerable<ClassJob> optionsList, CancellationToken cancellationToken = default)
        => AbstractSearchAddon<ClassJob, LargeClassJobListItemNode>.ShowAsync<ClassJobSearchAddon>(optionsList, cancellationToken);

    /// <inheritdoc />
    protected override void OnSearchInputReceived(ReadOnlySeString searchString) {
        var searchRegex = searchString.AsRegex();

        ResultsListNode?.Options = [
            .. OptionsList.Where(option => {
                if (searchRegex.IsMatch(option.Name.ToString())) return true;
                if (searchRegex.IsMatch(option.Abbreviation.ToString())) return true;

                return false;
            }),
        ];

        base.OnSearchInputReceived(searchString);
    }
}
