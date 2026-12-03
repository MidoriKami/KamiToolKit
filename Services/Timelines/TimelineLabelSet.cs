using System;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.System.Memory;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace KamiToolKit.Services.Timelines;

/// <summary>
/// Managed adaptor to the native structs. Not intended for external use.
/// </summary>
public unsafe class TimelineLabelSet : IDisposable {

    private List<TimelineKeyFrame> internalKeyFrames = [];

    internal AtkTimelineLabelSet* InternalLabelSet;

    /// <summary>
    /// Constructs a new <see cref="TimelineLabelSet"/>
    /// </summary>
    public TimelineLabelSet() {
        InternalLabelSet = IMemorySpace.GetUISpace()->MallocZeroed<AtkTimelineLabelSet>();

        InternalLabelSet->StartFrameIdx = 0;
        InternalLabelSet->EndFrameIdx = 0;
        InternalLabelSet->LabelKeyGroup.Type = AtkTimelineKeyGroupType.Label;
    }

    /// <summary>
    /// Gets or sets start frame id.
    /// </summary>
    public int StartFrameId {
        get => InternalLabelSet->StartFrameIdx;
        set => InternalLabelSet->StartFrameIdx = (ushort)value;
    }

    /// <summary>
    /// Gets or sets end frame id.
    /// </summary>
    public int EndFrameId {
        get => InternalLabelSet->EndFrameIdx;
        set => InternalLabelSet->EndFrameIdx = (ushort)value;
    }

    /// <summary>
    /// Gets or sets the keyframe label sets.
    /// </summary>
    public List<TimelineKeyFrame> Labels {
        get => internalKeyFrames;
        set {
            internalKeyFrames = value;
            Resync();
        }
    }

    /// <inheritdoc />
    public void Dispose() {
        if (InternalLabelSet is null) return;

        IMemorySpace.Free(InternalLabelSet->LabelKeyGroup.KeyFrames);
        InternalLabelSet->LabelKeyGroup.KeyFrames = null;
        InternalLabelSet->LabelKeyGroup.KeyFrameCount = 0;

        IMemorySpace.Free(InternalLabelSet);
        InternalLabelSet = null;
    }

    private void Resync() {
        ref var keyGroup = ref InternalLabelSet->LabelKeyGroup;

        // Free existing array, we will completely rebuild it
        if (keyGroup.KeyFrames is not null) {
            IMemorySpace.Free(keyGroup.KeyFrames);
            keyGroup.KeyFrames = null;
        }

        // Allocate new array
        keyGroup.KeyFrames = IMemorySpace.GetUISpace()->AllocateZeroedArray<AtkTimelineKeyFrame>(internalKeyFrames.Count);

        var index = 0;
        foreach (var keyFrame in internalKeyFrames) {
            keyGroup.KeyFrames[index] = keyFrame;
            index++;
        }

        keyGroup.KeyFrameCount = (ushort)internalKeyFrames.Count;
    }
}
