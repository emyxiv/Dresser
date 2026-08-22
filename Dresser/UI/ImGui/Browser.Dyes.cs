using System.Numerics;

using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Interfaces;
using Dresser.Models;
using Dresser.Models.Colors;

namespace Dresser.Gui
{
	public partial class GearBrowser
	{
		private Vector2 DrawInfoSearchBarDyes(Vector2 posInfoSearchInitial, float darkenAmount) {
			return posInfoSearchInitial;
		}
		public readonly DyePicker<ItemColor> ColorPickerItem;
		public readonly DyePicker<HairColor> ColorPickerHair;

		private void DrawDyes() {
			// item
			if(ConfigurationManager.Config.CurrentGearSelectedSlot.IsGlamourPlateSlotAble()) {
				ColorPickerItem.Draw();
				return;
			}

			// hair
			if(ConfigurationManager.Config.CurrentGearSelectedSlot == Enums.SlotEx.HairStyle) {
				ColorPickerHair.Draw();
				return;
			}
		}

		public void SetColorPicker(IColorable? colorable, bool applyPreviousDyesToNewItem = false) {
			if(colorable is InventoryItem item) {
				ColorPickerItem.SetSelection(item, applyPreviousDyesToNewItem: applyPreviousDyesToNewItem);
			}

			if(colorable is InventoryHairStyle hair) {
				ColorPickerHair.SetSelection(hair, applyPreviousDyesToNewItem: applyPreviousDyesToNewItem);
			}
		}
		public void CircleClicked(ColorSlot colorSlot) {
			var slotable = PluginServices.ApplyGearChange.GetCurrentPlateItemCurrentSlot();
			if(slotable is InventoryItem) {
				ColorPickerItem.CircleIndex(colorSlot);
			}

			if(slotable is InventoryHairStyle) {
				ColorPickerHair.CircleIndex(colorSlot);
			}
		}
	}
}