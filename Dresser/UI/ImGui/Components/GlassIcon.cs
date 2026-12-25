using System.Numerics;

using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;

using Dresser.Interfaces;
using Dresser.Models;

namespace Dresser.Gui.Components {
	public class GlassIcon : SlotIcon {
		protected override void TooltipPartPostTitle(IIconable iconable, float sizeMod){}
		protected override void TooltipPartIconSide(IIconable iconable, float sizeMod){}
		protected override void TooltipPartBelowIcon(IIconable iconable, float sizeMod){
			if(iconable is not InventoryGlasses glasses) return;
			var unlockerItem = glasses.ToItem();
			DrawUnlockItemHint(unlockerItem);

		}
	}
}
