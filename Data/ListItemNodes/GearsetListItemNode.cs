using FFXIVClientStructs.FFXIV.Client.UI.Misc;

namespace KamiToolKit.Data.ListItemNodes;

/// <summary>
/// Compact list item node that displays a gearset's class job icon and name.
/// </summary>
public class GearsetListItemNode : CompactListItemNode<int> {

    /// <inheritdoc/>
    protected override unsafe void SetNodeData(int gearsetId) {
        var gearsetInfo = RaptureGearsetModule.Instance()->GetGearset(gearsetId);
        if (gearsetInfo is null) return;

        IconImageNode.IconId = (uint) (gearsetInfo->ClassJob + 62000);
        LabelTextNode.String = gearsetInfo->NameString;
    }
}
