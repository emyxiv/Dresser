using System.Numerics;

using Dresser.Services;
using Dresser.UI.Ktk.Nodes.Base;

using KamiToolKit.Nodes;

namespace Dresser.UI.Ktk.Nodes;

public class ToggleIconNode : ToggleNode {
    protected override UldBundle HighlightPartBundle() => UldBundle.Buddy_HighlightSmall;

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public IconImageNode ImageNode { get; }
    private ImageNode CapImageNode { get; }

    /// <summary>
    /// Gets or sets the iconId used for the displayed icon.
    /// </summary>
    public uint IconId {
        get => ImageNode.IconId;
        set => ImageNode.IconId = value;
    }


    public unsafe ToggleIconNode() : base() {

        ImageNode = new IconImageNode {
            TextureSize = new Vector2(32.0f, 32.0f),
            FitTexture = true,
        };
        ImageNode.AttachNode(this);

        CapImageNode = new ImageNode {
            // TextureSize = new Vector2(32.0f, 32.0f),
            // FitTexture = true,
            WrapMode = KamiToolKit.Enums.WrapMode.Stretch,
            TextureResolveTheme = false,

        };

        CapImageNode.AddPart(PluginServices.UldPartResolver.Resolve(UldBundle.ItemCapNormal) ?? throw new System.Exception($"Failed to resolve {UldBundle.ItemCapNormal.Handle} for cap image toggle"));
        CapImageNode.AttachNode(this);

    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        // Adjust cap size/pos
        var capSizeDiff = Size * 0.125f;
        var capIconSize = Size - capSizeDiff;
        var hardOffset = new Vector2(0, Size.Y * 0.02f); // hard offset height of 2%
        var capIconOffset = capSizeDiff / 2 + hardOffset; // half so it's centered
        CapImageNode.Size = capIconSize;
        CapImageNode.Position = capIconOffset;

        // adjust icon size/pos according to cap size/pos
        var sizeDiff = CapImageNode.Size * 0.125f;
        var iconSize = CapImageNode.Size - sizeDiff;
        var iconOffset = CapImageNode.Position + (sizeDiff / 2); // half so it's centered
        ImageNode.Size = iconSize;
        ImageNode.Position = iconOffset;
    }

}

