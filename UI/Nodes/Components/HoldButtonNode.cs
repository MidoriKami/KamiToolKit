using System;
using System.Numerics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.Core.Primitives;
using KamiToolKit.Internal.Classes;
using KamiToolKit.Services.Timelines;
using KamiToolKit.UI.Nodes.Parts;
using KamiToolKit.UI.Nodes.Simplified;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.UI.Nodes.Components;

/// <summary>
/// Implementation of the game's HoldButton and associated component.
/// </summary>
public unsafe class HoldButtonNode : ComponentNode<AtkComponentHoldButton, AtkUldComponentDataHoldButton>, IHoldButtonNode {

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public NineGridNode BackgroundNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public NineGridNode FrameNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public HoldButtonProgressNode ProgressNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public TextNode TextNode { get; }

    /// <inheritdoc/>
    public bool UnlockAfterClick { get; set; }

    /// <summary>
    /// Action that is invoked when the button is clicked.
    /// </summary>
    public Action<HoldButtonNode>? OnClick { get; set; }

    /// <inheritdoc/>
    public Vector4 TextColor {
        get => TextNode.TextColor;
        set => TextNode.TextColor = value;
    }

    /// <inheritdoc/>
    public Vector4 TextOutlineColor {
        get => TextNode.TextOutlineColor;
        set => TextNode.TextOutlineColor = value;
    }

    /// <inheritdoc/>
    public ReadOnlySeString String {
        get => TextNode.String;
        set => TextNode.String = value;
    }

    /// <inheritdoc/>
    public AlignmentType AlignmentType {
        get => TextNode.AlignmentType;
        set => TextNode.AlignmentType = value;
    }

    /// <inheritdoc/>
    public FontType FontType {
        get => TextNode.FontType;
        set => TextNode.FontType = value;
    }

    /// <inheritdoc/>
    public TextFlags TextFlags {
        get => TextNode.TextFlags;
        set => TextNode.TextFlags = value;
    }

    /// <inheritdoc/>
    public uint FontSize {
        get => TextNode.FontSize;
        set => TextNode.FontSize = value;
    }

    /// <inheritdoc/>
    public void Reset() {
        Component->IsTargetReached = false;
        Component->IsEventFired = false;
        Component->Progress.StartValue = 0;
        Component->Progress.TargetValue = 0;
        Component->Progress.CurrentValue = 0;
        Component->Progress.EndValue = 0;
    }

    /// <summary>
    /// Constructs a new <see cref="HoldButtonNode"/>.
    /// </summary>
    public HoldButtonNode() {
        SetInternalComponentType(ComponentType.HoldButton);

        BackgroundNode = new SimpleNineGridNode {
            TexturePath = "ui/uld/LongPressButtonA.tex",
            TextureCoordinates = new Vector2(0.0f, 0.0f),
            TextureSize = new Vector2(100.0f, 36.0f),
            Size = new Vector2(100.0f, 36.0f),
            LeftOffset = 16,
            RightOffset = 16,
        };
        BackgroundNode.AttachNode(this);

        ProgressNode = new HoldButtonProgressNode {
            Size = new Vector2(100.0f, 36.0f),
        };
        ProgressNode.AttachNode(this);

        FrameNode = new SimpleNineGridNode {
            TexturePath = "ui/uld/LongPressButtonA.tex",
            TextureCoordinates = new Vector2(0.0f, 72.0f),
            TextureSize = new Vector2(100.0f, 36.0f),
            Size = new Vector2(100.0f, 36.0f),
        };
        FrameNode.AttachNode(this);

        TextNode = new TextNode {
            Position = new Vector2(16.0f, 8.0f),
            Size = new Vector2(68.0f, 20.0f),
            AlignmentType = AlignmentType.Center,
            String = IDataManager.Get().GetExcelSheet<Addon>().GetRow(1).Text,
        };
        TextNode.AttachNode(this);

        Data->Nodes[0] = TextNode.NodeId;
        Data->Nodes[1] = BackgroundNode.NodeId;
        Data->Nodes[2] = ProgressNode.NodeId;
        Data->Nodes[3] = ProgressNode.ImageNode.NodeId;

        InitializeComponentEvents();

        AddEvent(AtkEventType.ButtonClick, ClickHandler);

        BuildTimelines();
    }

    private void ClickHandler() {
        OnClick?.Invoke(this);

        if (UnlockAfterClick) {
            Reset();
        }
    }

    private void BuildTimelines() {
        AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 20)
            .AddLabel(1, 17, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(10, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(11, 101, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(20, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .EndFrameSet()
            .Build()
        );

        BackgroundNode.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 10)
            .AddFrame(1, new Vector2(0, 0))
            .AddFrame(1, alpha: 255)
            .AddFrame(1, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(11, 17)
            .AddFrame(11, new Vector2(0, 0))
            .AddFrame(13, new Vector2(0, 0))
            .AddFrame(11, alpha: 255)
            .AddFrame(13, alpha: 255)
            .AddFrame(11, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(13, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(18, 26)
            .AddFrame(18, new Vector2(0, 1))
            .AddFrame(18, alpha: 255)
            .AddFrame(18, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(27, 36)
            .AddFrame(27, new Vector2(0, 0))
            .AddFrame(27, alpha: 178)
            .AddFrame(27, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(50, 50, 50))
            .EndFrameSet()
            .BeginFrameSet(37, 46)
            .AddFrame(37, new Vector2(0, 0))
            .AddFrame(37, alpha: 255)
            .AddFrame(37, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(47, 53)
            .AddFrame(47, new Vector2(0, 0))
            .AddFrame(53, new Vector2(0, 0))
            .AddFrame(47, alpha: 255)
            .AddFrame(53, alpha: 255)
            .AddFrame(47, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(53, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(54, 64)
            .AddFrame(54, new Vector2(0, 0))
            .AddFrame(54, alpha: 255)
            .AddFrame(54, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(65, 71)
            .AddFrame(65, new Vector2(0, 0))
            .AddFrame(71, new Vector2(0, 0))
            .AddFrame(65, alpha: 255)
            .AddFrame(71, alpha: 255)
            .AddFrame(65, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(71, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .Build()
        );

        ProgressNode.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 83)
            .AddLabel(1, 29, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(60, 30, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(61, 31, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(73, 32, AtkTimelineJumpBehavior.PlayOnce, 31)
            .AddLabel(74, 33, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(83, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .EndFrameSet()
            .BeginFrameSet(18, 26)
            .AddEmptyFrame(18)
            .EndFrameSet()
            .BeginFrameSet(37, 53)
            .AddEmptyFrame(37)
            .EndFrameSet()
            .BeginFrameSet(54, 71)
            .AddEmptyFrame(54)
            .EndFrameSet()
            .Build()
        );

        FrameNode.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 10)
            .AddFrame(1, new Vector2(0, 0))
            .AddFrame(1, alpha: 255)
            .AddFrame(1, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(11, 17)
            .AddFrame(11, new Vector2(0, 0))
            .AddFrame(13, new Vector2(0, 0))
            .AddFrame(11, alpha: 255)
            .AddFrame(13, alpha: 255)
            .AddFrame(11, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(13, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(95, 95, 95))
            .EndFrameSet()
            .BeginFrameSet(18, 26)
            .AddFrame(18, new Vector2(0, 0))
            .AddFrame(18, alpha: 255)
            .AddFrame(18, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(95, 95, 95))
            .EndFrameSet()
            .BeginFrameSet(27, 36)
            .AddFrame(27, new Vector2(0, 0))
            .AddFrame(27, alpha: 178)
            .AddFrame(27, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(50, 50, 50))
            .EndFrameSet()
            .BeginFrameSet(37, 46)
            .AddFrame(37, new Vector2(0, 0))
            .AddFrame(37, alpha: 255)
            .AddFrame(37, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(95, 95, 95))
            .EndFrameSet()
            .BeginFrameSet(47, 53)
            .AddFrame(47, new Vector2(0, 0))
            .AddFrame(53, new Vector2(0, 0))
            .AddFrame(47, alpha: 255)
            .AddFrame(53, alpha: 255)
            .AddFrame(47, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(95, 95, 95))
            .AddFrame(53, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(54, 64)
            .AddFrame(54, new Vector2(0, 0))
            .AddFrame(54, alpha: 255)
            .AddFrame(54, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(95, 95, 95))
            .EndFrameSet()
            .BeginFrameSet(65, 71)
            .AddFrame(65, new Vector2(0, 0))
            .AddFrame(71, new Vector2(0, 0))
            .AddFrame(65, alpha: 255)
            .AddFrame(71, alpha: 255)
            .AddFrame(65, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(95, 95, 95))
            .AddFrame(71, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .Build()
        );

        TextNode.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 10)
            .AddFrame(1, new Vector2(16, 8))
            .AddFrame(1, alpha: 255)
            .AddFrame(1, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(11, 17)
            .AddFrame(11, new Vector2(16, 8))
            .AddFrame(11, alpha: 255)
            .AddFrame(11, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(18, 26)
            .AddFrame(18, new Vector2(16, 9))
            .AddFrame(18, alpha: 255)
            .AddFrame(18, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(27, 36)
            .AddFrame(27, new Vector2(16, 8))
            .AddFrame(27, alpha: 153)
            .AddFrame(27, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(80, 80, 80))
            .EndFrameSet()
            .BeginFrameSet(37, 46)
            .AddFrame(37, new Vector2(16, 8))
            .AddFrame(37, alpha: 255)
            .AddFrame(37, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(47, 53)
            .AddFrame(47, new Vector2(16, 8))
            .AddFrame(47, alpha: 255)
            .AddFrame(47, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(54, 64)
            .AddFrame(54, new Vector2(16, 8))
            .AddFrame(54, alpha: 255)
            .AddFrame(54, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(65, 71)
            .AddFrame(65, new Vector2(16, 8))
            .AddFrame(65, alpha: 255)
            .AddFrame(65, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .Build()
        );
    }
}
