using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;

using Dresser.Interfaces;
using Dresser.Models;

namespace Dresser.Gui.Components {
	public class GlassIcon : SlotIcon {

		protected override void DrawHoverTooltip(IIconable iconable, ISharedImmediateTexture? image, float sizeMod = 1) {
			if(iconable is not InventoryGlasses glasses) return;
			ImGui.TextDisabled($"{glasses.FormattedName()}");
		}

	}
}
