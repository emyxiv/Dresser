using System;
using System.Numerics;

using Dresser.Services;

using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

using KamiToolKit.Nodes;
using KamiToolKit.Nodes.Simplified;

namespace Dresser.UI.Ktk.Nodes.Base;

public abstract class ToggleNode : SimpleComponentNode {
    protected readonly ImageNode highlightNode; // For selected

    abstract protected UldBundle HighlightPartBundle();
    // abstract protected Vector2 HighlightSizeOffset();


    /// <summary>
    /// Action executed on toggle
    /// </summary>
    public required Action<bool> OnToggle;

    /// <summary>
    /// Name of the property in config, if it must toggle a boolean
    /// </summary>
    /// <example>
    /// nameof(Configuration.SomePropName)
    /// </example>
    public string? ConfigProperty {
        get;
        set {
            field = value;
            if(Configuration.TryGetConfig<bool>(value, out var state)) {
                IsToggled = state;
            }
        }

    } = null;

    private bool IsToggled {
        get;
        set {
            field = value;
            highlightNode.IsVisible = value;
            // lowlightNode.IsVisible = !value;
        }
    }
    public unsafe ToggleNode() : base() {
        highlightNode = new ImageNode {
            // NodeId = 999,
            TextureResolveTheme = false,
            IsVisible = false,

            // Size = new Vector2(_imageHighlightSize),
            WrapMode = KamiToolKit.Enums.WrapMode.Stretch,
            DrawFlags = KamiToolKit.Enums.DrawFlags.RenderOnTop,

        };
        SetHighlightPartBundle();
        highlightNode.AttachNode(this);

        // SFX
        CollisionNode.AddEvent(AtkEventType.MouseOver, () => UIGlobals.PlaySoundEffect(0));
        CollisionNode.AddEvent(AtkEventType.MouseClick, () => UIGlobals.PlaySoundEffect(1));

        // Toggle state on click
        CollisionNode.AddEvent(AtkEventType.MouseClick, ToggleValue);
    }

    private unsafe void SetHighlightPartBundle() {
        var value = HighlightPartBundle();

        highlightNode.AddPart(PluginServices.UldPartResolver.Resolve(value) ?? throw new System.Exception($"Failed to resolve {value.Handle} for highlight image toggle"));
    }
    protected void ToggleValue() {
        IsToggled = !IsToggled;
        Configuration.TrySetConfig(ConfigProperty, IsToggled);
        OnToggle.Invoke(IsToggled);
    }
    protected unsafe override void OnUpdate(AtkComponentBase* thisPtr, float delta) {

        // on update, check the state of the config if it exsits
        if(Configuration.TryGetConfig<bool>(ConfigProperty, out var state)) {
            IsToggled = state;
        }

        base.OnUpdate(thisPtr, delta);
    }
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        highlightNode.Size = Size;
        highlightNode.Position = Vector2.Zero;
    }
}
