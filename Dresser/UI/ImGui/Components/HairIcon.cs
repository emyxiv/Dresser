using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;

using Dresser.Interfaces;
using Dresser.Logic;
using Dresser.Models;
using static Dresser.Services.Storage;

namespace Dresser.Gui.Components {
	public class HairIcon : SlotIcon {

		protected override void DrawHoverTooltip(IIconable iconable, ISharedImmediateTexture? image, float sizeMod = 1) {
			if(iconable is not InventoryHairStyle hair) return;


			if (image == null && !ConfigurationManager.Config.ShowImagesInBrowser) image = IconWrapper.Get(iconable);

			ImGui.Image(image.GetWrapOrEmpty().Handle, IconSize * 4);

			ImGui.TextColored(RarityColor(iconable), $"{hair.FormattedName()}");

			TooltipPartBelowIcon(iconable, sizeMod);
		}
		protected override void TooltipPartBelowIcon(IIconable iconable, float sizeMod) {
			if(iconable is not InventoryHairStyle hair) return;
			var unlockerItem = hair.ToItem();
			DrawUnlockItemHint(unlockerItem);

		}

	}
}
