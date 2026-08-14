using System.Numerics;

using Dresser.Services;
using Dresser.UI.Ktk.Nodes.Base;

using KamiToolKit.Nodes;

namespace Dresser.UI.Ktk.Nodes;

public class ImageToggleNode : ToggleNode {
    protected override UldBundle HighlightPartBundle() => UldBundle.CircleLargeHighlight;

    private readonly ImageNode imageNode;
    public unsafe required UldBundle PartBundle {
        get;
        set {
            field = value;
            imageNode.AddPart(PluginServices.UldPartResolver.Resolve(value) ?? throw new System.Exception($"Failed to resolve {value.Handle} for image toggle"));
        }
    }

    public ImageToggleNode() : base(){
        imageNode = new ImageNode {
            TextureResolveTheme = false,
            WrapMode = KamiToolKit.Enums.WrapMode.Stretch,
        };
        imageNode.AttachNode(this);
    }


    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        imageNode.Size = Size;
        imageNode.Position = Vector2.Zero;
    }
}
