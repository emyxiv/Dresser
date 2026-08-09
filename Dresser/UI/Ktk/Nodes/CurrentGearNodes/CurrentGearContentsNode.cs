
using System;
using System.Linq;
using System.Numerics;

using Dresser.Logic;

using FFXIVClientStructs.FFXIV.Component.GUI;

using KamiToolKit.Classes;
using KamiToolKit.Enums;
using KamiToolKit.Nodes;

namespace Dresser.UI.Ktk.Nodes.CurrentGearNodes;

public unsafe class CurrentGearContentsNode : HorizontalFlexNode {
    public SlotsGridNode SlotsGrid = null!;
    private readonly AtkUnitBase* _parentAddon;
    public PlateSelectorNode PlateSelector = null!;
    public PreviewNode? PreviewNode = null;

    public CurrentGearContentsNode(AtkUnitBase* parentAddon) {
        _parentAddon = parentAddon;
        PopulateNodes();
        RecalculateLayout();
    }
    private void PopulateNodes() {
        // plate selector
        PlateSelector = new PlateSelectorNode() {
            // Position = new Vector2(0, 0),
            // Size = new Vector2(200, 30),
            MaxRows = ConfigurationManager.Config.NumberofPendingPlateNextColumn,
            NodeFlags = NodeFlags.Visible | NodeFlags.Enabled | NodeFlags.EmitsEvents,
        };
        this.AddNode(PlateSelector);

        // preview
        if (ConfigurationManager.Config.CurrentGearKtkEnablePreview && PluginServices.PreviewAgent.IsReady()) {
            PreviewNode = new PreviewNode(_parentAddon) {
                // Position = new Vector2(10.0f, 10.0f),
                NodeFlags = NodeFlags.Visible | NodeFlags.Enabled | NodeFlags.EmitsEvents,
            };
            this.AddNode(PreviewNode);
        }

        // item slots
        SlotsGrid = new SlotsGridNode {
            // Position = new Vector2(PlateSelector.Size.X + Padding, 0),
            Size = new Vector2(48, 48) * new Vector2(2, 6),
            GridSize = new GridSize(2, 6),
            Scale = new Vector2(SlotsGridNode.SlotScale),
        };
        SlotsGrid.Setup();
        this.AddNode(SlotsGrid);
        PluginLog.Debug($"created SlotsGrid: {SlotsGrid.GridSize} {SlotsGrid.GridSize}");

        // adjust size
        Width = NodeList.Sum(node => node.Width * node.ScaleX) + (NodeList.Count * ItemSpacing);
    }
    void ClearNodes() {
        NodeList.Clear();

        SlotsGrid?.Dispose();
        PreviewNode?.Dispose();
        PlateSelector?.Dispose();

        SlotsGrid = null!;
        PreviewNode = null;
        PlateSelector = null!;
    }


    public void OnUpdate() {
        // change nodes if needed
        if (HasPreviewConfigChanged()) {
            ClearNodes();
            PopulateNodes();
        }
        SlotsGrid.OnUpdate();

    }

    /// <inheritdoc />
    protected override void OnRecalculateLayout() {
        // var step = Width / NodeList.Count;

        if (NodeList.Count != 0 && AlignmentFlags.HasFlag(FlexFlags.FitContentHeight)) {
            Height = NodeList.Max(node => node.Height * node.ScaleY);
        }

        foreach (var index in Enumerable.Range(0, NodeList.Count)) {

            // if (AlignmentFlags.HasFlag(FlexFlags.CenterHorizontally)) {
            //     NodeList[index].X = step * index + step / 2.0f - NodeList[index].Width / 2.0f;
            // }
            // else {
            //     NodeList[index].X = step * index;
            // }
            var previousNodes = NodeList.Take(index);
            NodeList[index].X = previousNodes.Sum(node => node.Width * node.ScaleX) + (previousNodes.Count() * ItemSpacing);

            if (AlignmentFlags.HasFlag(FlexFlags.FitHeight)) {
                NodeList[index].Height = Height;
            }

            if (AlignmentFlags.HasFlag(FlexFlags.CenterVertically)) {
                NodeList[index].Y = Height / 2 - NodeList[index].Height / 2;
            }

            // if (AlignmentFlags.HasFlag(FlexFlags.FitWidth)) {
            //     NodeList[index].Width = step - ItemSpacing;
            // }
        }
    }
    private bool HasPreviewConfigChanged() {
        var previewConfig = ConfigurationManager.Config.CurrentGearKtkEnablePreview;
        var previewPresent = PreviewNode != null;
        return previewConfig != previewPresent;
    }
}
