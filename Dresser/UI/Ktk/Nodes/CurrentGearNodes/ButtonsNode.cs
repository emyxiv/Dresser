
using System;
using System.Linq;
using System.Numerics;

using Dresser.Extensions;
using Dresser.Logic;
using Dresser.Services;

using FFXIVClientStructs.FFXIV.Component.GUI;

using KamiToolKit.Classes;
using KamiToolKit.Enums;
using KamiToolKit.Nodes;

namespace Dresser.UI.Ktk.Nodes.CurrentGearNodes;

public unsafe class ButtonsNode : HorizontalFlexNode {
    public required PreviewNode? PreviewNode;

    public ButtonsNode() {

        Toggle(UldBundle.CircleSmallWeapon,   nameof(Configuration.CurrentGearDisplayWeapon), (isEnabled) => PluginServices.Context.LocalPlayer?.SetWeaponVisibility(),    "Hide/Display main and offhand weapons.");
        Toggle(UldBundle.CircleSmallHat,      nameof(Configuration.CurrentGearDisplayHat),    (isEnabled) => PluginServices.Context.LocalPlayer?.SetHatVisibility(),       "Hide/Display headgear.");
        Toggle(UldBundle.CircleSmallVisor,    nameof(Configuration.CurrentGearDisplayVisor),  (isEnabled) => PluginServices.Context.LocalPlayer?.SetVisorVisibility(),     "Manually adjust visor.");
        Toggle(UldBundle.CircleSmallViewport, null,                                           (isEnabled) => PluginServices.PreviewAgent.ToggleDrawWeapon(isEnabled),      "Sheathe/Draw Weapon.");
        Toggle(UldBundle.CircleSmallVisor,    nameof(Configuration.CurrentGearDisplayGear),   (isEnabled) => PluginServices.PreviewAgent.ToggleDisplayGear(isEnabled),     "Display Gear");
        if (PluginServices.Context.MustGlamourerApply()) {
            ToggleIcon(PluginServices.Storage.ChangePoseIconId, null, (isEnabled) => PluginServices.Actions.ExecuteChangePosture(), "Click to Change posture\nHold shift + click to disable/enable auto change posture\n(Character Configuration > Control Settings > Character > Randomize idle animation)");
        }

        RecalculateLayout();
    }

    private ImageToggleNode Toggle(UldBundle uldBundle, string? configProperty, Action<bool> onToggle, string tooltip) {
        var toggleNode = new ImageToggleNode() {
            Size = new Vector2(28.0f, 28.0f),
            NodeFlags = NodeFlags.Visible | NodeFlags.Enabled | NodeFlags.EmitsEvents,
            TextTooltip = tooltip,

            OnToggle = onToggle,
            PartBundle = uldBundle,
            ConfigProperty = configProperty,
        };

        this.AddNode(toggleNode);
        return toggleNode;
    }
    private ToggleIconNode ToggleIcon(uint iconId, string? configProperty, Action<bool> onToggle, string tooltip) {
        var toggleNode = new ToggleIconNode() {
            Size = new Vector2(32.0f, 32.0f),
            NodeFlags = NodeFlags.Visible | NodeFlags.Enabled | NodeFlags.EmitsEvents,
            TextTooltip = tooltip,

            OnToggle = onToggle,
            IconId = iconId,
            ConfigProperty = configProperty,
        };
        this.AddNode(toggleNode);
        return toggleNode;
    }
}