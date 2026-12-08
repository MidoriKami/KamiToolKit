using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Data.ListItemNodes;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.Controls.Search;

/// <summary>
/// Implementation of <see cref="AbstractSearchAddon{T,TU}"/> for use with Gearsets.
/// By default, will populate <see cref="AbstractSearchAddon{T,TU}.OptionsList"/> with all available gearsets on open.
/// </summary>
public class GearsetSearchAddon : AbstractSearchAddon<RaptureGearsetModule.GearsetEntry, GearsetListItemNode>, ISearchAddon<RaptureGearsetModule.GearsetEntry> {

    /// <summary>
    /// Constructs a new <see cref="GearsetSearchAddon"/> instance.
    /// </summary>
    [SetsRequiredMembers]
    public GearsetSearchAddon() {
        InternalName = "GearsetSearch";
        Title = "Gearset Search";
    }

    /// <inheritdoc />
    public static Task<IReadOnlyList<RaptureGearsetModule.GearsetEntry>?> ShowAsync(CancellationToken cancellationToken = default)
        => AbstractSearchAddon<RaptureGearsetModule.GearsetEntry, GearsetListItemNode>.ShowAsync<GearsetSearchAddon>(cancellationToken);

    /// <inheritdoc />
    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        OptionsList = [
            .. RaptureGearsetModule.Instance()->Entries
                .ToArray()
                .Where(entry => entry.Flags.HasFlag(RaptureGearsetModule.GearsetFlag.Exists))
                .OrderBy(entry => entry.Id),
        ];

        base.OnSetup(addon, atkValueSpan);
    }

    /// <inheritdoc />
    protected override void OnSearchInputReceived(ReadOnlySeString searchString) {
        var searchRegex = searchString.AsRegex();

        ResultsListNode?.Options = [
            .. OptionsList.Where(option => searchRegex.IsMatch(option.NameString)),
        ];

        base.OnSearchInputReceived(searchString);
    }
}
