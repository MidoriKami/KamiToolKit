using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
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
public sealed class GearsetSearchAddon : AbstractSearchAddon<RaptureGearsetModule.GearsetEntry, LargeGearsetListItemNode>, ISearchAddon<RaptureGearsetModule.GearsetEntry> {

    /// <summary>
    /// Constructs a new <see cref="GearsetSearchAddon"/> instance.
    /// </summary>
    [SetsRequiredMembers]
    public GearsetSearchAddon() {
        InternalName = "GearsetSearch";
        Title = "Gearset Search";
        Size = new Vector2(275.0f, 555.0f);
        AllowMultiselect = true;
    }

    /// <inheritdoc />
    public static Task<IReadOnlyList<RaptureGearsetModule.GearsetEntry>?> ShowAsync(CancellationToken cancellationToken = default)
        => AbstractSearchAddon<RaptureGearsetModule.GearsetEntry, LargeGearsetListItemNode>.ShowAsync<GearsetSearchAddon>(cancellationToken);

    /// <inheritdoc />
    public static Task<IReadOnlyList<RaptureGearsetModule.GearsetEntry>?> ShowAsync(IEnumerable<RaptureGearsetModule.GearsetEntry> optionsList, CancellationToken cancellationToken = default)
        => AbstractSearchAddon<RaptureGearsetModule.GearsetEntry, LargeGearsetListItemNode>.ShowAsync<GearsetSearchAddon>(optionsList, cancellationToken);

    /// <inheritdoc />
    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        if (!HasExplicitOptions) {
            OptionsList = [
                .. RaptureGearsetModule.Instance()->Entries
                    .ToArray()
                    .Where(entry => entry.Flags.HasFlag(RaptureGearsetModule.GearsetFlag.Exists))
                    .OrderBy(entry => entry.Id),
            ];
        }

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
