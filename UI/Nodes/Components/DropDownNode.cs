using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.Core.Primitives;
using KamiToolKit.Internal.Classes;
using KamiToolKit.Services.Timelines;
using KamiToolKit.UI.Events;
using KamiToolKit.UI.Nodes.Layout;
using KamiToolKit.UI.Nodes.Simplified;
using Lumina.Data.Parsing.Uld;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;
using Action = System.Action;

namespace KamiToolKit.UI.Nodes.Components;

/// <summary>
/// Specialization of <see cref="DropDownNode{T}"/> for strings.
/// </summary>
public class StringDropDownNode : DropDownNode<string> {

    /// <inheritdoc />
    public StringDropDownNode()
        => GetLabelFunction = entry => entry;
}

/// <summary>
/// Specialization of <see cref="DropDownNode{T}"/> for enums.
/// </summary>
public class EnumDropDownNode<T> : DropDownNode<T> where T : Enum {

    /// <inheritdoc />
    public EnumDropDownNode()
        => GetLabelFunction = entry => entry.Description;
}

/// <summary>
/// Custom implementation of a native DropDownNode.
/// </summary>
/// <typeparam name="T">Data type this dropdown node is representing.</typeparam>
public unsafe class DropDownNode<T> : ComponentNode<AtkComponentButton, AtkUldComponentDataButton>, IDropDownNode<T> {

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public NineGridNode BackgroundNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public ImageNode CollapseArrowNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public CollisionNode DropDownFocusCollisionNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public TextNode LabelNode { get; }

    /// <inheritdoc />
    public override ReadOnlySeString TextTooltip {
        get => CollisionNode.TextTooltip;
        set => CollisionNode.TextTooltip = value;
    }

    /// <inheritdoc/>
    public LayoutFill LayoutFill { get; set; } = LayoutFill.Horizontal;

    /// <inheritdoc/>
    public bool IsCollapsed { get; private set; } = true;

    /// <inheritdoc/>
    public int MaxListOptions {
        get;
        set {
            field = value;
            if (popupInitialized) {
                RebuildPopupList();
            }
        }
    } = 5;

    /// <inheritdoc/>
    public float? PopupWidth { get; set; }

    /// <inheritdoc/>
    public Action<T>? OnOptionSelected { get; set; }

    /// <inheritdoc/>
    public Action<bool>? OnCollapseToggled { get; set; }

    /// <inheritdoc/>
    public Action? OnUncollapsed { get; set; }

    /// <inheritdoc/>
    public Action? OnUncollapsing { get; set; }

    /// <inheritdoc/>
    public Action? OnCollapsed { get; set; }

    /// <inheritdoc/>
    public List<T> Options {
        get;
        set {
            field = value;
            UpdatePlaceholderLabel();

            if (popupInitialized) {
                RebuildPopupList();
            }
        }
    } = [];

    /// <inheritdoc/>
    public bool ShowPlaceholderString {
        get => LabelNode.IsVisible;
        set => LabelNode.IsVisible = value;
    }

    /// <inheritdoc/>
    public ReadOnlySeString PlaceholderString {
        get;
        set {
            field = value;
            UpdatePlaceholderLabel();

            if (Options.Count is not 0 && PlaceholderString.IsEmpty) {
                UpdateLabel(SelectedOption);
            }
        }
    }

    /// <inheritdoc/>
    public uint PlaceholderStringTextId {
        get => LabelNode.TextId;
        set => LabelNode.TextId = value;
    }

    /// <inheritdoc/>
    public NodeData.SheetType PlaceHolderStringSheetType {
        get => LabelNode.SheetType;
        set => LabelNode.SheetType = value;
    }

    /// <inheritdoc/>
    public T? SelectedOption {
        get;
        set {
            field = value;
            UpdateLabel(value);
            UpdatePopupListSelection();
        }
    }

    /// <inheritdoc />
    public void SetValueSilent(T value)
        => SelectedOption = value;

    /// <inheritdoc/>
    public void Collapse(bool playSoundEffect = true) {
        if (!IsEnabled) return;
        if (IsCollapsed) return;

        outsideClickEventListener?.RemoveEvent(AtkEventType.MouseDown);

        IsCollapsed = true;
        Timeline?.PlayAnimation(4);

        PopupContainerNode.IsVisible = false;

        PopupContainerNode.RemoveDrawFlags(DrawFlags.RenderOnTop);

        PopupContainerNode.ClearFocus();
        ClearPopupListNavigation();

        if (ParentAddon is not null) {
            ClearFocusable(ParentAddon);
        }

        if (playSoundEffect && Component->SoundEffectId is not -1) {
            Component->PlaySoundEffect();
        }

        DropDownFocusCollisionNode.IsVisible = false;
        DropDownFocusCollisionNode.Size = new Vector2(0.0f, 0.0f);

        SetFocus();

        OnCollapsed?.Invoke();
    }

    /// <inheritdoc/>
    public void Uncollapse(bool playSoundEffect = true) {
        if (!IsEnabled) return;
        if (!IsCollapsed) return;

        OnUncollapsing?.Invoke();

        IsCollapsed = false;
        Timeline?.PlayAnimation(11);

        // Lazy create list only when it's needed.
        EnsurePopupInitialized();

        PopupListNode.ResetScroll();
        UpdatePopupListSelection();
        UpdatePopupListNavigation();

        PopupContainerNode.IsVisible = true;
        PopupContainerNode.AddDrawFlags(DrawFlags.RenderOnTop);

        if (ParentAddon is not null) {
            SetFocusable(ParentAddon);
        }

        if (playSoundEffect && Component->SoundEffectId is not -1) {
            Component->PlaySoundEffect();
        }

        if (ParentAddon is not null) {
            MoveListOnScreen();

            PopupContainerNode.ReattachNode(ParentAddon->RootNode);

            outsideClickEventListener ??= new ViewportEventListener(OnViewportMouseDown);
            outsideClickEventListener.AddEvent(AtkEventType.MouseDown, PopupContainerNode);
        }

        FocusFirstPopupListItem();

        OnUncollapsed?.Invoke();
    }

    /// <inheritdoc/>
    public void Toggle(bool playSoundEffect = true) {
        if (!IsEnabled) return;

        if (IsCollapsed) {
            Uncollapse(playSoundEffect);
        }
        else {
            Collapse(playSoundEffect);
        }

        OnCollapseToggled?.Invoke(IsCollapsed);
    }

    /// <inheritdoc/>
    public void SetCollapsed(bool isCollapsed, bool playSoundEffect = true) {
        if (!IsEnabled) return;

        if (isCollapsed) {
            Collapse(playSoundEffect);
        }
        else {
            Uncollapse(playSoundEffect);
        }
    }

    /// <inheritdoc/>
    public Func<T, ReadOnlySeString>? GetLabelFunction { get; set; }

    /// <inheritdoc/>
    public Func<T, ReadOnlySeString>? GetSelectedLabelFunction { get; set; }

    /// <summary>
    /// Constructs a new <see cref="DropDownNode{T}"/>.
    /// </summary>
    public DropDownNode() {
        SetInternalComponentType(ComponentType.Button);

        BackgroundNode = new SimpleNineGridNode {
            TexturePath = "ui/uld/DropDownA.tex",
            TextureSize = new Vector2(44.0f, 23.0f),
            TextureCoordinates = new Vector2(0.0f, 0.0f),
            Size = new Vector2(250.0f, 24.0f),
            Height = 23.0f,
            LeftOffset = 16.0f,
            RightOffset = 16.0f,
        };
        BackgroundNode.AttachNode(this);

        CollapseArrowNode = new SimpleImageNode {
            TexturePath = "ui/uld/DropDownA.tex",
            TextureCoordinates = new Vector2(44.0f, 0.0f),
            TextureSize = new Vector2(12.0f, 12.0f),
            Position = new Vector2(6.0f, 17.0f),
            Size = new Vector2(12.0f, 12.0f),
            WrapMode = WrapMode.Stretch,
        };
        CollapseArrowNode.AttachNode(this);

        LabelNode = new TextNode {
            Position = new Vector2(20.0f, 0.0f),
            Size = new Vector2(218.0f, 21.0f),
            FontType = FontType.Axis,
            FontSize = 12,
            AlignmentType = AlignmentType.Left,
            TextColor = ColorHelper.GetColor(50),
            TextOutlineColor = ColorHelper.GetColor(7),
            TextFlags = TextFlags.Ellipsis,
        };
        LabelNode.AttachNode(this);

        // Manually set the placeholder text string, as using textId will overwrite our placeholder on attach.
        LabelNode.String = IDataManager.Get().GetExcelSheet<Addon>().GetRow(1818).Text;

        PopupContainerNode = new SimpleComponentNode {
            Position = new Vector2(4.0f, 21.0f),
            Size = new Vector2(242.0f, 243.0f),
            IsVisible = false,
        };
        PopupContainerNode.AttachNode(this);

        PopupBackgroundNode = new SimpleNineGridNode {
            TexturePath = "ui/uld/ListB.tex",
            TextureCoordinates = new Vector2(0.0f, 0.0f),
            TextureSize = new Vector2(32.0f, 32.0f),
            TopOffset = 10,
            BottomOffset = 12,
            LeftOffset = 10,
            RightOffset = 10,
        };
        PopupBackgroundNode.AttachNode(PopupContainerNode);

        PopupListNode = new ListNode<T, DropDownListItemNode<T>> {
            NodeReferenceData = this,
            OnOptionSelected = OnPopupOptionSelected,
            ShowPlaceholderString = false,
            AutoResetScroll = true,
            AllowMultipleSelection = false,
            SelectOnNavigation = false,
            AllowReselection = true,
            WrapNavigation = false,
        };
        PopupListNode.AttachNode(PopupContainerNode);

        DropDownFocusCollisionNode = new CollisionNode();
        DropDownFocusCollisionNode.AttachNode(PopupContainerNode, NodePosition.AfterTarget);

        BuildTimelines();

        Timeline?.PlayAnimation(4);

        CollisionNode.ShowClickableCursor = true;
        CollisionNode.AddEvent(AtkEventType.MouseOver, () => Timeline?.PlayAnimation(IsCollapsed ? 2 : 9));
        CollisionNode.AddEvent(AtkEventType.MouseOut, () => Timeline?.PlayAnimation(IsCollapsed ? 4 : 11));
        AddEvent(AtkEventType.ButtonClick, () => Toggle());

        Data->Nodes[0] = LabelNode.NodeId;
        Data->Nodes[1] = BackgroundNode.NodeId;

        InitializeComponentEvents();
        Component->SoundEffectId = 1;
        Component->SetEnabledState(true);
    }

    /// <inheritdoc />
    protected override void Dispose(bool isNativeDestructor) {
        if (IsDisposed) return;

        outsideClickEventListener?.Dispose();
        outsideClickEventListener = null;

        if (isFocusSet && !isNativeDestructor) {
            if (ParentAddon is not null) {
                ClearFocusable(ParentAddon);
            }
        }

        base.Dispose(isNativeDestructor);
    }

    /// <inheritdoc />
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        BackgroundNode.Size = new Vector2(Width, Height - 1.0f);
        LabelNode.Size = new Vector2(Width - 32.0f, Height - 3.0f);

        if (popupInitialized) {
            RebuildPopupList();
        }
    }

    private void MoveListOnScreen() {
        if (ParentAddon is null) return;

        var horizontalOffset = (Width - PopupContainerNode.Width) / 2.0f;
        PopupContainerNode.Position = (ScreenPosition - ParentAddon->Position) / ParentAddon->Scale + new Vector2(horizontalOffset, Height - 4.0f);

        var screenSize = AtkStage.Instance()->ScreenSize;

        var scale = ParentAddon->Scale;
        var scaledListSize = PopupContainerNode.Size * scale;
        if (PopupContainerNode.ScreenPosition.X + scaledListSize.X > screenSize.Width) {
            PopupContainerNode.X += (screenSize.Width - PopupContainerNode.ScreenPosition.X - scaledListSize.X - 4f) / scale;
        }
        else if (PopupContainerNode.ScreenPosition.X < 0) {
            PopupContainerNode.X -= PopupContainerNode.ScreenPosition.X / scale;
        }

        if (PopupContainerNode.ScreenPosition.Y + scaledListSize.Y > screenSize.Height) {
            PopupContainerNode.Y += (screenSize.Height - PopupContainerNode.ScreenPosition.Y - scaledListSize.Y) / scale;
        }
    }

    private void EnsurePopupInitialized() {
        if (popupInitialized) return;
        popupInitialized = true;

        RebuildPopupList();
    }

    private void RebuildPopupList() {
        ResizePopupList();
        PopupListNode.Options = Options;
        UpdatePopupListSelection();
        UpdatePopupListNavigation();

        if (!IsCollapsed && ParentAddon is not null) {
            MoveListOnScreen();
        }
    }

    private void ResizePopupList() {
        PopupContainerNode.Size = new Vector2(PopupWidth ?? Width - 8.0f, GetPopupListHeight());

        PopupBackgroundNode.Size = PopupContainerNode.Size;
        PopupContainerNode.Position = new Vector2(0.0f, 0.0f);

        PopupListNode.Size = new Vector2(PopupContainerNode.Width - 16.0f, PopupBackgroundNode.Height - 18.0f);
        PopupListNode.Position = new Vector2(8.0f, 6.0f);
    }

    private void UpdatePopupListSelection() {
        if (!popupInitialized) return;

        PopupListNode.SelectedOptions.Clear();
        if (SelectedOption is { } selectedOption) {
            PopupListNode.SelectedOptions.Add(selectedOption);
        }

        PopupListNode.Update();
    }

    private void UpdatePopupListNavigation() {
        var navigationTargets = NavigationTree.GetNavigationTargets(PopupListNode).ToList();

        ClearPopupListNavigation();

        // Note, we start nav from 254 and work backwards, to prevent overlapping with already existing nav indexes.
        const int maxNavigationIndex = byte.MaxValue - 1;
        if (navigationTargets.Count is 0 or > maxNavigationIndex) return;

        var firstIndex = maxNavigationIndex - navigationTargets.Count + 1;
        PopupContainerNode.NavIndex = (byte)(firstIndex - 1);

        foreach (var (index, target) in navigationTargets.Index()) {
            target.NavIndex = (byte)(firstIndex + index);
        }

        PopupListNode.UpdateNavigation();
        PopupContainerNode.NavUp = navigationTargets[^1].NavIndex;
        PopupContainerNode.NavDown = navigationTargets[0].NavIndex;
    }

    private void ClearPopupListNavigation() {
        PopupContainerNode.NavIndex = 0;
        PopupContainerNode.NavLeft = 0;
        PopupContainerNode.NavRight = 0;
        PopupContainerNode.NavUp = 0;
        PopupContainerNode.NavDown = 0;

        foreach (var target in NavigationTree.GetNavigationTargets(PopupListNode)) {
            target.NavIndex = 0;
            target.NavLeft = 0;
            target.NavRight = 0;
            target.NavUp = 0;
            target.NavDown = 0;
        }
    }

    private void FocusFirstPopupListItem() {
        var firstNavigationTarget = NavigationTree.GetNavigationTargets(PopupListNode).FirstOrDefault();
        if (firstNavigationTarget is IFocusable focusable) {
            focusable.SetFocus();
            return;
        }

        PopupContainerNode.SetFocus();
    }

    private void OnPopupOptionSelected(T entry) {
        SelectedOption = entry;
        OnOptionSelected?.Invoke(entry);
        Collapse();
    }

    /// <inheritdoc />
    public void RefreshLabel() {
        UpdateLabel(SelectedOption);
    }

    private void UpdatePlaceholderLabel() {
        if (Options.Count is 0) {
            LabelNode.String = PlaceholderString.IsEmpty ? "Empty Options, No Placeholder" : PlaceholderString;
        }
        else if (PlaceholderString is { IsEmpty: false } placeholder) {
            LabelNode.String = placeholder;
        }
    }

    private void UpdateLabel(T? entry) {
        if (entry is null) {
            LabelNode.String = PlaceholderString.IsEmpty ? IDataManager.Get().GetExcelSheet<Addon>().GetRow(1818).Text : PlaceholderString;
        }
        else {
            LabelNode.String = GetSelectedLabelFunction?.Invoke(entry)
                ?? GetLabelFunction?.Invoke(entry)
                ?? "DropDownNode.GetLabelFunction was not set.";
        }
    }

    private float GetPopupListHeight() {
        var buttonCount = Math.Min(MaxListOptions, Options.Count);
        return buttonCount * 22.0f + 18.0f;
    }

    /// <summary>
    /// Sets this node as being interactable outside the bounds of the target window.
    /// </summary>
    /// <remarks>
    /// If the addon already has two additional focusable nodes set, this will do nothing.
    /// </remarks>
    public void SetFocusable(AtkUnitBase* addon) {
        foreach (ref var focusableNode in addon->AdditionalFocusableNodes) {
            if (focusableNode.Value is null) {
                focusableNode = PopupContainerNode.ResNode;
                isFocusSet = true;
            }
        }
    }

    /// <summary>
    /// Clears this node as being interactable outside the bounds of the target window.
    /// </summary>
    /// <param name="addon"></param>
    public void ClearFocusable(AtkUnitBase* addon) {
        foreach (ref var focusableNode in addon->AdditionalFocusableNodes) {
            if (focusableNode.Value == PopupContainerNode.ResNode) {
                focusableNode = null;
                isFocusSet = false;
            }
        }
    }

    private void OnViewportMouseDown(AtkEventListener* thisPtr, AtkEventType eventType, int eventParam, AtkEvent* atkEvent, AtkEventData* atkEventData) {
        if (IsCollapsed) return;
        if (CollisionNode.CheckCollision(atkEventData)) return;
        if (PopupContainerNode.CheckCollision(atkEventData)) return;

        Collapse();
    }

    private SimpleComponentNode PopupContainerNode { get; }
    private SimpleNineGridNode PopupBackgroundNode { get; }

    private ListNode<T, DropDownListItemNode<T>> PopupListNode { get; }
    private ViewportEventListener? outsideClickEventListener;
    private bool isFocusSet;
    private bool popupInitialized;

    private void BuildTimelines() {
        AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 120)
            .AddLabel(1, 1, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(9, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(10, 2, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(19, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(20, 3, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(29, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(30, 7, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(39, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(40, 6, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(49, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(50, 4, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(59, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(60, 8, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(69, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(70, 9, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(79, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(80, 10, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(89, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(90, 14, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(99, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(100, 13, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(109, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .AddLabel(110, 11, AtkTimelineJumpBehavior.Start, 0)
            .AddLabel(120, 0, AtkTimelineJumpBehavior.PlayOnce, 0)
            .EndFrameSet()
            .Build()
        );
        CollapseArrowNode.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 9)
            .AddFrame(1, position: new Vector2(6, 17), rotation: 4.712389f, alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(10, 19)
            .AddFrame(10, position: new Vector2(6, 17), rotation: 4.712389f, alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(12, position: new Vector2(6, 17), rotation: 4.712389f, alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(20, 29)
            .AddFrame(20, position: new Vector2(6, 18), rotation: 4.712389f, alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(30, 39)
            .AddFrame(30, position: new Vector2(6, 17), rotation: 4.712389f, alpha: 178, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(50, 50, 50))
            .EndFrameSet()
            .BeginFrameSet(40, 49)
            .AddFrame(40, position: new Vector2(6, 17), rotation: 4.712389f, alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(50, 59)
            .AddFrame(50, position: new Vector2(6, 17), rotation: 4.712389f, alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(52, position: new Vector2(6, 17), rotation: 4.712389f, alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(60, 69)
            .AddFrame(60, position: new Vector2(6, 6), rotation: 0, alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(70, 79)
            .AddFrame(70, position: new Vector2(6, 6), rotation: 0, alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(72, position: new Vector2(6, 6), rotation: 0, alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(80, 89)
            .AddFrame(80, position: new Vector2(6, 7), rotation: 0, alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(90, 99)
            .AddFrame(90, position: new Vector2(6, 6), rotation: 0, alpha: 178, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(50, 50, 50))
            .EndFrameSet()
            .BeginFrameSet(100, 109)
            .AddFrame(100, position: new Vector2(6, 6), rotation: 0, alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(110, 120)
            .AddFrame(110, position: new Vector2(6, 6), rotation: 0, alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(112, position: new Vector2(6, 6), rotation: 0, alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .Build()
        );

        LabelNode.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 9)
            .AddFrame(1, position: new Vector2(20, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(10, 19)
            .AddFrame(10, position: new Vector2(20, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(20, 29)
            .AddFrame(20, position: new Vector2(20, 1), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(30, 39)
            .AddFrame(30, position: new Vector2(20, 0), alpha: 153, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(80, 80, 80))
            .EndFrameSet()
            .BeginFrameSet(40, 49)
            .AddFrame(40, position: new Vector2(20, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(50, 59)
            .AddFrame(50, position: new Vector2(20, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(60, 69)
            .AddFrame(60, position: new Vector2(20, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(70, 79)
            .AddFrame(70, position: new Vector2(20, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(80, 89)
            .AddFrame(80, position: new Vector2(20, 1), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(90, 99)
            .AddFrame(90, position: new Vector2(20, 0), alpha: 153, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(80, 80, 80))
            .EndFrameSet()
            .BeginFrameSet(100, 109)
            .AddFrame(100, position: new Vector2(20, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(110, 120)
            .AddFrame(110, position: new Vector2(20, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .Build()
        );

        BackgroundNode.AddTimeline(new TimelineBuilder()
            .BeginFrameSet(1, 9)
            .AddFrame(1, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(10, 19)
            .AddFrame(10, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(12, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(20, 29)
            .AddFrame(20, position: new Vector2(0, 1), alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(30, 39)
            .AddFrame(30, position: new Vector2(0, 0), alpha: 178, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(50, 50, 50))
            .EndFrameSet()
            .BeginFrameSet(40, 49)
            .AddFrame(40, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(50, 59)
            .AddFrame(50, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(52, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(60, 69)
            .AddFrame(60, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(70, 79)
            .AddFrame(70, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(72, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(80, 89)
            .AddFrame(80, position: new Vector2(0, 1), alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(90, 99)
            .AddFrame(90, position: new Vector2(0, 0), alpha: 178, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(50, 50, 50))
            .EndFrameSet()
            .BeginFrameSet(100, 109)
            .AddFrame(100, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .BeginFrameSet(110, 120)
            .AddFrame(110, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(16, 16, 16), multiplyColor: new Vector3(100, 100, 100))
            .AddFrame(112, position: new Vector2(0, 0), alpha: 255, addColor: new Vector3(0, 0, 0), multiplyColor: new Vector3(100, 100, 100))
            .EndFrameSet()
            .Build()
        );
    }
}
