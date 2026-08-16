using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;

using Dresser.Interfaces;
using Dresser.Models;

namespace Dresser.Gui.Components {
	public class HairIcon : SlotIcon {

		protected override void DrawHoverTooltip(IIconable iconable, ISharedImmediateTexture? image, float sizeMod = 1) {
			if(iconable is not InventoryHairStyle hair) return;
			ImGui.TextDisabled($"{hair.FormattedName()}");
		}

	}
}
