
using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Logic;
using Dresser.Models;
using Dresser.Models.DyeHistory;
using Dresser.Gui;
using Dresser.Interfaces;

namespace Dresser.Services {
	public partial class ApplyGearChange {

		private static History DyeHistory = new();

		/// <summary>Records a dye change in the history unless it originates from an undo/redo action.</summary>
		public static void DyeHistoryAdd(ushort plate, SlotEx slot, ushort dyeIndex, ushort dyeIdFrom, ushort dyeIdTo, bool isUndoOrRedo = false) {
			if (isUndoOrRedo) return; // do not add a history entry if this is an undo or redo
			DyeHistory.GetHistory(plate).AddEntry(slot, dyeIndex, dyeIdFrom, dyeIdTo);
		}
		/// <summary>Undoes the last dye change on the current plate.</summary>
		public void DyeHistoryUndo()
			=> DyeHistoryUndoOrRedo(false);
		/// <summary>Redoes the last undone dye change on the current plate.</summary>
		public void DyeHistoryRedo()
			=> DyeHistoryUndoOrRedo(true);
		/// <summary>Applies an undo or redo step from the dye history of the current plate.</summary>
		private void DyeHistoryUndoOrRedo(bool forward) {
			var previous = DyeHistory.GetHistory(ConfigurationManager.Config.SelectedCurrentPlate).UndoOrRedo(forward);
			if (previous == null) return;
			ApplyDye(ConfigurationManager.Config.SelectedCurrentPlate, previous.Slot, (byte)previous.DyeIdTo, previous.DyeIndex, true);
		}
		/// <summary>Returns the dye history entries for the currently selected plate.</summary>
		public Plate GetCurrentPlateDyeHistory() {
			return DyeHistory.GetHistory(ConfigurationManager.Config.SelectedCurrentPlate);
		}


		/// <summary>Opens the dye picker for the given item (not yet implemented).</summary>
		public void ExecuteCurrentContextDye(InventoryItem item) {
			PluginLog.Warning("TODO: open dye picker");
		}
		/// <summary>Removes both dye channels from the given item.</summary>
		public void ExecuteCurrentContextRemoveDye(InventoryItem item) {
			item.Stain = 0;
			item.Stain2 = 0;
		}
		/// <summary>Applies a dye to a specific slot/channel on a plate and refreshes the player appearance.</summary>
		public void ApplyDye(ushort plateNumber, SlotEx slot, byte stain, ushort stainIndex, bool isUndoOrRedo = false) {
			if (ConfigurationManager.Config.PendingPlateItemsCurrentChar.TryGetValue(plateNumber, out var plate)) {
				var applicable = plate.GetSlot(slot);
				if (applicable != null) {
					if(applicable is InventoryItem item) {
						switch (stainIndex) {
							case 1: DyeHistoryAdd(plateNumber, slot, stainIndex, item.Stain,  stain, isUndoOrRedo); item.Stain  = stain; break;
							case 2: DyeHistoryAdd(plateNumber, slot, stainIndex, item.Stain2, stain, isUndoOrRedo); item.Stain2 = stain; break;
						}
					}
					ApplyItemAppearanceOnPlayerWithMods(applicable, slot);
				}
			}
			CompileTodoTasks(ConfigurationManager.Config.SelectedCurrentPlate);
		}
		/// <summary>Swaps dye channel 1 and 2 for the currently selected slot. Returns false if no slot is selected.</summary>
		public bool SwapDyesForCurrentSlotInCurrentPlate() {
			if (GearBrowser.SelectedSlot == null) return false;
			var slot = GearBrowser.SelectedSlot.Value;
			var plateNumber = ConfigurationManager.Config.SelectedCurrentPlate;

			if (!ConfigurationManager.Config.PendingPlateItemsCurrentChar.TryGetValue(plateNumber, out var plate)) return false;
			var item = plate.GetSlot(slot);
			if (item == null) return false;

			SwapDyeCurrentPlateForItem(item, slot);

			CompileTodoTasks(ConfigurationManager.Config.SelectedCurrentPlate);
			return true;
		}
		/// <summary>Swaps dye channel 1 and 2 for every item on the current plate.</summary>
		public void SwapDyesForAllItemsInCurrentPlate() {
			if (!ConfigurationManager.Config.PendingPlateItemsCurrentChar.TryGetValue(ConfigurationManager.Config.SelectedCurrentPlate, out var plate)) return;
			foreach((var z,var x) in plate.Items) {
				if(x == null) continue;
				SwapDyeCurrentPlateForItem(x, z);
			}
			CompileTodoTasks(ConfigurationManager.Config.SelectedCurrentPlate);
		}
		/// <summary>Swaps dye channels on a single item and updates its appearance on the player.</summary>
		private void SwapDyeCurrentPlateForItem(ISlotable slotable, SlotEx slot) {
			if(slotable is IColorable item) {
				var s1 = item.Color0Id();
				var s2 = item.Color1Id();
				if (s1 == s2) return;
				DyeHistoryAdd(ConfigurationManager.Config.SelectedCurrentPlate, slot, 1, item.Color0Id(), s2);
				DyeHistoryAdd(ConfigurationManager.Config.SelectedCurrentPlate, slot, 2, item.Color1Id(), s1);
				item.Color0Id(s2);
				item.Color1Id(s1);
			}

			// change appearance for item
			ApplyItemAppearanceOnPlayerWithMods(slotable, slot);
		}

		/// <summary>Applies the dyes of the currently selected slot to all items on the plate.</summary>
		public void DyeAllWithCurrentSelectedSlot() {
			if (!ConfigurationManager.Config.PendingPlateItemsCurrentChar.TryGetValue(ConfigurationManager.Config.SelectedCurrentPlate, out var plate)) return;
			var itemModel = plate.GetSlot(ConfigurationManager.Config.CurrentGearSelectedSlot);
			if (itemModel == null || itemModel is not InventoryItem item) return; //
			DyeAllWith(item.Stain, item.Stain2);
		}
		/// <summary>Removes dyes from all items on the current plate.</summary>
		public void DyeAllWithNone() {
			if (!ConfigurationManager.Config.PendingPlateItemsCurrentChar.TryGetValue(ConfigurationManager.Config.SelectedCurrentPlate, out var plate)) return;
			var itemModel = plate.GetSlot(ConfigurationManager.Config.CurrentGearSelectedSlot);
			if (itemModel == null) return;
			DyeAllWith(0, 0);
		}
		/// <summary>Sets both dye channels on every dyeable item in the current plate and updates appearances.</summary>
		private void DyeAllWith(byte stain1, byte stain2) {
			if (!ConfigurationManager.Config.PendingPlateItemsCurrentChar.TryGetValue(ConfigurationManager.Config.SelectedCurrentPlate, out var plate)) return;
			foreach ((var slot, var slotable) in plate.Items) {
				if (slotable == null) continue;
				if (slotable is not InventoryItem item) continue;
				if (!item.Item.IsDyeable1()) continue;
				DyeHistoryAdd(ConfigurationManager.Config.SelectedCurrentPlate, slot, 1, item.Stain, stain1);
				item.Stain  = stain1;
				if (item.Item.IsDyeable2()) {
					DyeHistoryAdd(ConfigurationManager.Config.SelectedCurrentPlate, slot, 2, item.Stain2, stain2);
					item.Stain2 = stain2;
				}

				ApplyItemAppearanceOnPlayerWithMods(item, slot);
			}
			CompileTodoTasks(ConfigurationManager.Config.SelectedCurrentPlate);
		}
		/// <summary>Clears both dye channels on the currently selected slot.</summary>
		public void DyeWithNone() {
			if (!ConfigurationManager.Config.PendingPlateItemsCurrentChar.TryGetValue(ConfigurationManager.Config.SelectedCurrentPlate, out var plate)) return;
			var item = plate.GetSlot(ConfigurationManager.Config.CurrentGearSelectedSlot);
			if (item == null || item is not IColorable colorable) return;
			DyeHistoryAdd(ConfigurationManager.Config.SelectedCurrentPlate, ConfigurationManager.Config.CurrentGearSelectedSlot, 1, colorable.Color0Id(), 0);
			colorable.Color0Id(0);
			DyeHistoryAdd(ConfigurationManager.Config.SelectedCurrentPlate, ConfigurationManager.Config.CurrentGearSelectedSlot, 2, colorable.Color1Id(), 0);
			colorable.Color1Id(0);
			ApplyItemAppearanceOnPlayerWithMods(item, ConfigurationManager.Config.CurrentGearSelectedSlot);
			CompileTodoTasks(ConfigurationManager.Config.SelectedCurrentPlate);
		}
		/// <summary>Updates the dye picker state for a newly selected item, optionally carrying over previous dyes.</summary>
		public void DyePickerRefreshNewItem(IColorable? item, bool applyPreviousDyesToNewItem = false) {
			if (applyPreviousDyesToNewItem && ConfigurationManager.Config.DyePickerKeepApplyOnNewItem) {
				foreach ((var dyeIndex, var currentDye) in DyePicker.CurrentDyeList) {
					if (currentDye == null || item == null) continue;

					switch (dyeIndex) {
						case 1: item.Color0Id(currentDye.Value); break;
						case 2: item.Color1Id(currentDye.Value); break;
					}
				}
			}
			DyePicker.CurrentItem = item;
			if (item?.ColorCount() < DyePicker.DyeIndex) DyePicker.DyeIndex = item?.ColorCount() ?? 1;
			if (item?.ColorCount() > 0 && DyePicker.DyeIndex == 0) DyePicker.DyeIndex = 1;

		}
	}
}
