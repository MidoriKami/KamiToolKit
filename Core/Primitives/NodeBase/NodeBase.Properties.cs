using System;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Common.Math;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Internal.Classes;
using Bounds = KamiToolKit.UI.Bounds;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace KamiToolKit.Core.Primitives;

public abstract unsafe partial class NodeBase : INode {

    private static bool EnableSizingWarnings { get; set; } = false;
    private bool isInsideSizeChanged;
    private bool? hasCollision;
    private bool? hasClickableCursor;

    /// <summary>
    /// Gets or sets the nodes X position relative to its parent node.
    /// </summary>
    public virtual float X {
        get => ResNode->GetXFloat();
        set => ResNode->SetXFloat(value);
    }

    /// <summary>
    /// Gets or sets the nodes Y position relative to its parent node.
    /// </summary>
    public virtual float Y {
        get => ResNode->GetYFloat();
        set => ResNode->SetYFloat(value);
    }

    /// <summary>
    /// Gets or sets the nodes position relative to its parent node.
    /// </summary>
    public virtual Vector2 Position {
        get => ResNode->Position;
        set => ResNode->Position = value;
    }

    /// <summary>
    /// Gets or sets the nodes ScreenX position.
    /// </summary>
    /// <remarks>
    /// Setting this doesn't seem to do anything.
    /// </remarks>
    public virtual float ScreenX {
        get => ResNode->ScreenX;
        set => ResNode->ScreenX = value;
    }

    /// <summary>
    /// Gets or sets the nodes ScreenY position.
    /// </summary>
    /// <remarks>
    /// Setting this doesn't seem to do anything.
    /// </remarks>
    public virtual float ScreenY {
        get => ResNode->ScreenY;
        set => ResNode->ScreenY = value;
    }

    /// <summary>
    /// Gets the nodes screen position.
    /// </summary>
    public virtual Vector2 ScreenPosition
        => ResNode->ScreenPosition;

    /// <summary>
    /// Gets or sets this node's Width.
    /// </summary>
    /// <remarks>
    /// Triggers <see cref="OnSizeChanged"/>.
    /// </remarks>
    public virtual float Width {
        get => ResNode->GetWidth();
        set {
            if (value < 0) {
                if (EnableSizingWarnings) {
                    var stackTrace = new System.Diagnostics.StackTrace(true);

                    IPluginLog.Get().DebugWarning(
                        $"Attempted to set negative width ({value}): {GetType().Name}\nStackTrace:\n{stackTrace}"
                    );
                }
                return;
            }

            ResNode->SetWidth((ushort)value);
            if (value > 0 && Height > 0 && !isInsideSizeChanged) {
                using (SuppressSizeChanged()) {
                    OnSizeChanged();
                }
            }
        }
    }

    /// <summary>
    /// Gets or sets this node's Height.
    /// </summary>
    /// <remarks>
    /// Triggers <see cref="OnSizeChanged"/>
    /// </remarks>
    public virtual float Height {
        get => ResNode->GetHeight();
        set {
            if (value < 0) {
                if (EnableSizingWarnings) {
                    var stackTrace = new System.Diagnostics.StackTrace(true);

                    IPluginLog.Get().DebugWarning(
                        $"Attempted to set negative height ({value}): {GetType().Name}\nStackTrace:\n{stackTrace}"
                    );
                }
                return;
            }

            ResNode->SetHeight((ushort)value);

            if (value > 0 && Width > 0 && !isInsideSizeChanged) {
                using (SuppressSizeChanged()) {
                    OnSizeChanged();
                }
            }
        }
    }

    /// <summary>
    /// Gets or sets this node's Size.
    /// </summary>
    /// <remarks>
    /// Triggers <see cref="OnSizeChanged"/>
    /// </remarks>
    public virtual Vector2 Size {
        get => ResNode->Size;
        set {
            if (value.X < 0) {
                if (EnableSizingWarnings) {
                    var stackTrace = new System.Diagnostics.StackTrace(true);

                    IPluginLog.Get().DebugWarning(
                        $"Attempted to set negative size.X ({value}): {GetType().Name}\nStackTrace:\n{stackTrace}"
                    );
                }
                return;
            }

            if (value.Y < 0) {

                if (EnableSizingWarnings) {
                    var stackTrace = new System.Diagnostics.StackTrace(true);

                    IPluginLog.Get().DebugWarning(
                        $"Attempted to set negative size.Y ({value}): {GetType().Name}\nStackTrace:\n{stackTrace}"
                    );
                }

                return;
            }

            ResNode->SetWidth((ushort)value.X);
            ResNode->SetHeight((ushort)value.Y);

            if (value is { X: > 0, Y: > 0} && !isInsideSizeChanged) {
                using (SuppressSizeChanged()) {
                    OnSizeChanged();
                }
            }
        }
    }

    /// <summary>
    /// Gets this node's bounds.
    /// </summary>
    public Bounds Bounds
        => ResNode->Bounds;

    /// <summary>
    /// Gets this node's center point.
    /// </summary>
    public Vector2 Center
        => ResNode->Center;

    /// <summary>
    /// Gets or sets this node's scale in the X direction.
    /// </summary>
    public virtual float ScaleX {
        get => ResNode->GetScaleX();
        set => ResNode->SetScaleX(value);
    }

    /// <summary>
    /// Gets or sets this node's scale in the Y direction.
    /// </summary>
    public virtual float ScaleY {
        get => ResNode->GetScaleY();
        set => ResNode->SetScaleY(value);
    }

    /// <summary>
    /// Gets or sets this node's scale.
    /// </summary>
    public virtual Vector2 Scale {
        get => ResNode->Scale;
        set => ResNode->Scale = value;
    }

    /// <summary>
    /// Gets or sets this node's rotation <em>in Radians</em>.
    /// </summary>
    public virtual float Rotation {
        get => ResNode->GetRotation();
        set => ResNode->SetRotation(value);
    }

    /// <summary>
    /// Gets or sets this node's rotation in degrees.
    /// </summary>
    public virtual float RotationDegrees {
        get => ResNode->RotationDegrees;
        set => ResNode->RotationDegrees = value;
    }

    /// <summary>
    /// Gets or sets this node's origin's X position.
    /// </summary>
    /// <remarks>
    /// This is used as the reference position for animations.
    /// </remarks>
    public virtual float OriginX {
        get => ResNode->OriginX;
        set => ResNode->OriginX = value;
    }

    /// <summary>
    /// Gets or sets this node's origin's Y position.
    /// </summary>
    /// <remarks>
    /// This is used as the reference position for animations.
    /// </remarks>
    public virtual float OriginY {
        get => ResNode->OriginY;
        set => ResNode->OriginY = value;
    }

    /// <summary>
    /// Gets or sets this node's origin.
    /// </summary>
    /// <remarks>
    /// This is used as the reference position for animations.
    /// </remarks>
    public virtual Vector2 Origin {
        get => ResNode->Origin;
        set => ResNode->Origin = value;
    }

    /// <summary>
    /// Gets or sets this node's visibility.
    /// </summary>
    /// <remarks>
    /// Disables collision and clickable cursor flags while the node is hidden, restoring them when shown.
    /// </remarks>
    public virtual bool IsVisible {
        get => ResNode->Visible;
        set {
            if (ResNode->Visible == value) return;
            ResNode->Visible = value;
            ApplyInteractionFlags();
        }
    }

    /// <summary>
    /// Gets or sets the nodes flags.
    /// </summary>
    public NodeFlags NodeFlags {
        get {
            var flags = ResNode->NodeFlags;
            if (hasCollision is { } shouldHaveCollision) {
                flags = shouldHaveCollision ? flags | NodeFlags.HasCollision : flags & ~NodeFlags.HasCollision;
            }

            return flags;
        }
        set {
            hasCollision = value.HasFlag(NodeFlags.HasCollision);
            ResNode->NodeFlags = ResNode->Visible ? value : value & ~NodeFlags.HasCollision;
        }
    }

    /// <summary>
    /// Gets or sets this node's Color.
    /// </summary>
    /// <remarks>
    /// Expected value ranges are from 0.0f to 1.0f.
    /// </remarks>
    public virtual Vector4 Color {
        get => ResNode->ColorVector;
        set => ResNode->ColorVector = value;
    }

    /// <summary>
    /// Gets or sets this node's Color via HSVA.
    /// </summary>
    /// <remarks>
    /// Due to converting to and from HSVA there may be some error.
    /// </remarks>
    public virtual ColorHelpers.HsvaColor ColorHsva {
        get => ResNode->ColorHsva;
        set => ResNode->ColorHsva = value;
    }

    /// <summary>
    /// Gets or sets this node's Alpha value.
    /// </summary>
    /// <remarks>
    /// Expected value ranges are from 0.0f to 1.0f.
    /// </remarks>
    public virtual float Alpha {
        get => ResNode->Color.A;
        set => ResNode->SetAlpha((byte)(value * 255.0f));
    }

    /// <summary>
    /// Gets or sets this node's AddColor.
    /// </summary>
    /// <remarks>
    /// Expected value ranges from 0.0f to 1.0f.
    /// </remarks>
    public virtual Vector3 AddColor {
        get => ResNode->AddColor;
        set => ResNode->AddColor = value;
    }

    /// <summary>
    /// Gets or sets this node's AddColor via HSVA.
    /// </summary>
    /// <remarks>
    /// Due to converting to and from HSVA there may be some error.
    /// </remarks>
    public virtual ColorHelpers.HsvaColor AddColorHsva {
        get => ResNode->AddColorHsva;
        set => ResNode->AddColorHsva = value;
    }

    /// <summary>
    /// Gets or sets this node's MultiplyColor.
    /// </summary>
    /// <remarks>
    /// Expected value ranges from 0.0f to 1.0f.
    /// </remarks>
    public virtual Vector3 MultiplyColor {
        get => ResNode->MultiplyColor;
        set => ResNode->MultiplyColor = value;
    }

    /// <summary>
    /// Gets or sets this node's MultiplyColor via HSVA.
    /// </summary>
    /// <remarks>
    /// Due to converting to and from HSVA there may be some error.
    /// </remarks>
    public virtual ColorHelpers.HsvaColor MultiplyColorHsva {
        get => ResNode->MultiplyColorHsva;
        set => ResNode->MultiplyColorHsva = value;
    }

    /// <summary>
    /// Gets or sets this node's id.
    /// </summary>
    public uint NodeId {
        get => ResNode->NodeId;
        set => ResNode->NodeId = value;
    }

    /// <summary>
    /// Gets or sets this node's DrawFlags.
    /// </summary>
    public virtual DrawFlags DrawFlags {
        get {
            var flags = (DrawFlags)ResNode->DrawFlags;
            if (hasClickableCursor is { } shouldHaveClickableCursor) {
                flags = shouldHaveClickableCursor ? flags | DrawFlags.ClickableCursor : flags & ~DrawFlags.ClickableCursor;
            }

            return flags;
        }
        set {
            hasClickableCursor = value.HasFlag(DrawFlags.ClickableCursor);
            var effectiveFlags = ResNode->Visible ? value : value & ~DrawFlags.ClickableCursor;
            ResNode->DrawFlags = (uint)effectiveFlags & 0b1111_1111_1111_1100_0000_0011_1111_1111 |
                                 ResNode->DrawFlags & 0b0000_0000_0000_0011_1111_1100_0000_0000;
        }
    }

    /// <summary>
    /// Gets or sets this node's ClipCount.
    /// </summary>
    public virtual int ClipCount {
        get => (int)((ResNode->DrawFlags & 0b0000_0000_0000_0011_1111_1100_0000_0000) >> 10);
        set => ResNode->DrawFlags = (uint)(value << 10 & 0b0000_0000_0000_0011_1111_1100_0000_0000)
                                    | ResNode->DrawFlags & 0b1111_1111_1111_1100_0000_0011_1111_1111;
    }

    /// <summary>
    /// Add the specified draw flags to this node's DrawFlags.
    /// </summary>
    public void AddDrawFlags(params DrawFlags[] flags) {
        foreach (var flag in flags) {
            DrawFlags |= flag;
        }
    }

    /// <summary>
    /// Removes the specified draw flags from this node's DrawFlags.
    /// </summary>
    public void RemoveDrawFlags(params DrawFlags[] flags) {
        foreach (var flag in flags) {
            DrawFlags &= ~flag;
        }
    }

    /// <summary>
    /// Gets or sets this node's Priority.
    /// </summary>
    public int Priority {
        get => ResNode->GetPriority();
        set => ResNode->SetPriority((ushort)value);
    }

    /// <summary>
    /// Gets this node's child count.
    /// </summary>
    public virtual int ChildCount
        => ResNode->ChildCount;

    /// <summary>
    /// Add the specified node flags to this node's NodeFlags.
    /// </summary>
    /// <param name="flags"></param>
    public void AddNodeFlags(params NodeFlags[] flags) {
        foreach (var flag in flags) {
            NodeFlags |= flag;
        }
    }

    /// <summary>
    /// Remove the specified node flags from this node's NodeFlags.
    /// </summary>
    public void RemoveNodeFlags(params NodeFlags[] flags) {
        foreach (var flag in flags) {
            NodeFlags &= ~flag;
        }
    }

    /// <summary>
    /// Marks this node and all of its children as dirty causing the game to update them next frame.
    /// </summary>
    public void MarkDirty() {
        foreach (var child in GetAllChildren(this)) {
            child.ResNode->AddDrawFlag([DrawFlags.IsDirty]);
        }
        ResNode->AddDrawFlag([DrawFlags.IsDirty]);
    }

    /// <summary>
    /// Check collision with this node using short-value coords.
    /// </summary>
    public bool CheckCollision(short x, short y, bool inclusive = true)
        => ResNode->CheckCollision(x, y, inclusive);

    /// <summary>
    /// Check collision with this node using short-value coords.
    /// </summary>
    public bool CheckCollision(Vector2 position, bool inclusive = true)
        => ResNode->CheckCollision((short)position.X, (short)position.Y, inclusive);

    /// <summary>
    /// Check collision with this node using coords read from a AtkEventData object.
    /// </summary>
    public bool CheckCollision(AtkEventData* eventData, bool inclusive = true)
        => ResNode->CheckCollision(eventData, inclusive);

    /// <summary>
    /// Gets or sets this node's transform value.
    /// </summary>
    public Matrix2x2 Transform {
        get => ResNode->Transform;
        set => ResNode->Transform = value;
    }

    /// <summary>
    /// Overridable function that is called whenever this node's size is changed.
    /// </summary>
    protected virtual void OnSizeChanged() { }

    private void ApplyInteractionFlags() {
        hasCollision ??= ResNode->NodeFlags.HasFlag(NodeFlags.HasCollision);
        hasClickableCursor ??= (ResNode->DrawFlags & (uint)DrawFlags.ClickableCursor) != 0;

        if (ResNode->Visible && hasCollision.Value) {
            ResNode->NodeFlags |= NodeFlags.HasCollision;
        }
        else {
            ResNode->NodeFlags &= ~NodeFlags.HasCollision;
        }

        if (ResNode->Visible && hasClickableCursor.Value) {
            ResNode->DrawFlags |= (uint)DrawFlags.ClickableCursor;
        }
        else {
            ResNode->DrawFlags &= ~(uint)DrawFlags.ClickableCursor;
        }
    }

    private SizeChangedGuard SuppressSizeChanged() {
        isInsideSizeChanged = true;
        return new SizeChangedGuard(this);
    }

    private readonly struct SizeChangedGuard(NodeBase node) : IDisposable {
        public void Dispose() => node.isInsideSizeChanged = false;
    }
}
