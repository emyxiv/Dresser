using CriticalCommonLib.Extensions;
using CriticalCommonLib.Models;

using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Interfaces;
using Dresser.Interop.Agents;
using Dresser.Logic;
using Dresser.Services;

using Newtonsoft.Json;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using InventoryItem = Dresser.Models.InventoryItem;


namespace Dresser.Models {
	public struct InventoryItemSet {
		[JsonProperty (ItemTypeNameHandling = TypeNameHandling.Auto)]
		[JsonConverter(typeof(SlotableDictionaryConverter))]
		public Dictionary<SlotEx, ISlotable?> Items;
		public InventoryItemSet() {
			Items = new();
			EmptyAllItemsToNull();
		}
		public InventoryItemSet(Dictionary<SlotEx, ISlotable?> items) {
			Items = items;
		}
		public InventoryItemSet(SlotEx slot, ISlotable item) {
			Items = new Dictionary<SlotEx, ISlotable?> { { slot, item } };
		}
		public InventoryItemSet Copy() {
			return new InventoryItemSet(Items.ToDictionary(kvp => kvp.Key, kvp => kvp.Value?.Copy()));
		}
		public static explicit operator InventoryItemSet(FFXIVClientStructs.FFXIV.Client.UI.Agent.AgentMiragePrismMiragePlateData.GlamourPlate glamourPlate) {
			Dictionary<SlotEx, ISlotable?> dictionary = new();
			var array = glamourPlate.Items.ToArray();
			for (int i = 0; i < array.Length; i++) {
				var slotEx = ((GlamourPlateSlot)i).ToSlotEx();
				dictionary.Add(slotEx, InventoryItem.New(array[i].ItemId, array[i].StainIds[0], array[i].StainIds[1]));
			}
			return new InventoryItemSet(dictionary);
		}

		public void SetSlot(SlotEx slot, ISlotable? item)
			=> Items[slot] = item;
		public ISlotable? GetSlot(SlotEx slot) {
			return Items.GetValueOrDefault(slot);
		}
		public IModdable? GetSlotModdable(SlotEx slot) {
			var slotable = Items.GetValueOrDefault(slot);
			if(slotable is not IModdable moddable) return null;
			return moddable;
		}
		public IColorable? GetSlotColorable(SlotEx slot) {
			var slotable = Items.GetValueOrDefault(slot);
			if(slotable is not IColorable colorable) return null;
			return colorable;
		}
		public void RemoveSlot(SlotEx slot)
			=> Items.Remove(slot);
		public InventoryItemSet RemoveEmpty() {
			var glamourPlates = Enum.GetValues<SlotEx>().Cast<SlotEx>();
			foreach (var g in glamourPlates) {
				// 3 methods to detect empty items:
				//   - key/item doesn't exist
				//   - null
				//   - ItemId == 0
				if (Items.TryGetValue(g, out var item)) {
					if (item == null || !item.IsValidId()) {
						//this.Items.Remove(g); // here we use remove method
						Items[g] = null; // here we make it null
					}
				}
			}
			return this;
		}
		//=> new InventoryItemSet {
		//	Items = this.Items.Where(i => i.Value != null && i.Value.ItemId != 0).ToDictionary(i => i.Key, i => i.Value)
		//};

		public bool IsDifferentGlam(InventoryItemSet set2, out InventoryItemSet diffLeft, out InventoryItemSet diffRight) {
			var set1Items = Items;
			var set2Items = set2.Items;

			// diffLeft = items from set1 when there is a difference;
			diffLeft = new();
			diffRight = new();

			var slots = Enum.GetValues<SlotEx>().ToList();

			foreach (var slot in slots) {
				set1Items.TryGetValue(slot, out var item1);
				set2Items.TryGetValue(slot, out var item2);

				if (item1?.IsAppearanceDifferent(item2) ?? false) {
					diffLeft.SetSlot(slot, item1?.Clone());
					diffRight.SetSlot(slot, item2?.Clone());
				}

			}

			return diffLeft.Items.Any() || diffRight.Items.Any();
		}
		public bool IsEmpty() {
			return Items.Count == 0 || !Items.Any(i => i.Value != null);
		}
		public void EmptyAllItemsToNull() {
			foreach((var key, var item) in Items)
				Items[key] = key.ToZeroItem();
		}
		public void UpdateSourcesForOwnedItems() {
			var set = this;
			Task.Run(()=>{
				try {
					var ownedItems = PluginServices.AllaganTools.GetItemsLocalCharsRetainers(true).SelectMany(c => c.Value);
					if (ownedItems == null) return;

					if (!(ownedItems?.Count() > 0)) return;

					foreach ((var slot, var slotable) in set.Items) {
						if (slotable == null) continue;
						if (slotable is not InventoryItem item) continue;
						if (item is IModdable moddable && moddable.IsModded()) continue;

						var foundMatchingItem = ownedItems.Where(i => i.ItemId == item.ItemId && i.Stain == item.Stain && i.Stain2 == item.Stain2);
						if (!foundMatchingItem.Any())
							foundMatchingItem = ownedItems.Where(i => i.ItemId == item.ItemId && i.Stain == item.Stain);
						if (!foundMatchingItem.Any())
							foundMatchingItem = ownedItems.Where(i => i.ItemId == item.ItemId && i.Stain2 == item.Stain2);
						if (!foundMatchingItem.Any())
							foundMatchingItem = ownedItems.Where(i => i.ItemId == item.ItemId);

						if (foundMatchingItem.Any()) {
							var matchingItem = foundMatchingItem.First();
							if (matchingItem != null) {
								var matchingItemToProcess = matchingItem.Copy()!;
								if (matchingItemToProcess.Stain != item.Stain)
									matchingItemToProcess.Stain = item.Stain;
								if (matchingItemToProcess.Stain2 != item.Stain2)
									matchingItemToProcess.Stain2 = item.Stain2;

								set.Items[slot] = matchingItemToProcess;
							}
						}
					}
				} catch (Exception e) {
					PluginLog.Error(e, "Error on UpdateSourcesForOwnedItems");
				}
			});
		}
		public List<InventoryItem> FindNotOwned() {
			var list = new List<InventoryItem>();
			var ownedItems = PluginServices.AllaganTools.GetItemsLocalCharsRetainers(true).SelectMany(c => c.Value).Where(i=>i.SortedCategory == InventoryCategory.Armoire || i.SortedCategory == InventoryCategory.GlamourChest);

			foreach ((var slot, var slotable) in Items) {
				if (slotable == null) continue;
				if (slotable is not InventoryItem item) continue;
				var foundMatchingItem = ownedItems.Where(i => i.ItemId == item.ItemId && i.Stain == item.Stain && i.Stain2 == item.Stain2);
				if (!foundMatchingItem.Any())
					foundMatchingItem = ownedItems.Where(i => i.ItemId == item.ItemId && i.Stain == item.Stain);
				if (!foundMatchingItem.Any())
					foundMatchingItem = ownedItems.Where(i => i.ItemId == item.ItemId && i.Stain2 == item.Stain2);
				if (!foundMatchingItem.Any())
					foundMatchingItem = ownedItems.Where(i => i.ItemId == item.ItemId);

				if ( foundMatchingItem.Any(i=>i.Stain != item.Stain)) {
					// found items with unmatching dye
					// check for dyes
					// get only the first item found
					list.Add(item.GetDyesInInventories(1).First());
				}
				if ( foundMatchingItem.Any(i=>i.Stain2 != item.Stain2)) {
					list.Add(item.GetDyesInInventories(2).First());
				}
				if(!foundMatchingItem.Any()) {
					list.Add(item.Clone() as InventoryItem);
					if (item.Item.IsDyeable1() && item.Stain != 0) // also add needed dye in the list
						list.Add(item.GetDyesInInventories(1).First());
					if (item.Item.IsDyeable2() && item.Stain2 != 0) // also add needed dye in the list
						list.Add(item.GetDyesInInventories(2).First());
				}

			}

			return FindDuplicatesAndIncreaseQuantity(list)
				.OrderBy(i=>i.SortedContainer)
				.ToList();
		}

		public static IEnumerable<InventoryItem> FindDuplicatesAndIncreaseQuantity(IEnumerable<InventoryItem> items) {
			var itemGroups = items
				.GroupBy(item => item) // Group items by their values
				.ToList(); // Convert to list to avoid re-evaluation of the grouping

			foreach (var group in itemGroups) {
				var occurrences = (uint)group.Count();
				var item = group.Key; // get lead item
				item.QuantityNeeded = occurrences; // set needed quantity in lead item
			}

			return itemGroups
				.Select(group => group.Key); // Include all items from each group
		}

		public readonly bool HasModdedItem()
			=> Items.Any(i => i.Value is IModdable m && m.IsModded());
		public readonly bool HasMod((string Path, string Name)? mod)
			=> Items.Any(i => i.Value is IModdable m && m.IsMod(mod));
		public readonly IEnumerable<(string Path, string Name)?> Mods() {
			return Items.Where(i => i.Value is IModdable m && m.IsModded()).Select(i => (i.Value as IModdable)?.GetMod()).Distinct();
		}
		public readonly void ApplyAppearance() {
			var character = PluginServices.Context.LocalPlayer;
			if(character == null) return;
			// PluginLog.Debug($"================== > SET SET ITEM ApplyAppearance =============");
			PluginServices.Glamourer.SetSet(character, this);
			// PluginServices.Context.LocalPlayer?.EquipSet(this);
		}

		public readonly override string ToString() {
			string ret = "Plate contents:";

			foreach ((var s, var i) in Items) {
				ret += $"\n{i?.FormattedName() ?? "Unknown item"} {i?.Id()}";
			}
			return ret;
		}

		public readonly Dictionary<SlotEx, InventoryItem> ItemsGlamourDresser() {
			return Items
				.Select(kp=>(Slot: kp.Key, Item: kp.Value is InventoryItem item ? item : null)) // convert to IventoryItem or null
				.Where(kp=>kp.Item != null) // remove nulls
				.ToDictionary()!; // force not nullable
		}

		public readonly string ToGlamaholicText(string? plateName) {
			var name = (plateName == null ? "" : plateName + " ") + Extensions.System.GenerateRandom(5); // add a token to avoid same name export

			var text = new List<string> {
                name, // Todo: change automated
                "---"
            };
			var itemNames = ItemsGlamourDresser()
				.Select(kp => {

					var slotName = kp.Key.ToGlamourPlateSlot().ToString();
					var item = kp.Value;
					var itemName = item.FormattedName;

					var isStained  = item.Stain  != 0 && item.Stain2 != 0;
					var stain0Name = item.Stain  != 0 ? item.StainName() : null;
					var stain1Name = item.Stain2 != 0 ? item.Stain2Name() : null;

					var stainNames = " (";
					stainNames += stain0Name ?? "-";
					stainNames += stain1Name ?? "";
					stainNames += ")";

					return $"{slotName}:"
						+$" {itemName}"
						+$" {(isStained ? stainNames : "")}";
				}
			);
			text = [.. text, .. itemNames];

			return string.Join("\n", text);
		}
		public readonly string ToGlamaholicJson(string? plateName) {
			var name = (plateName == null ? "" : plateName + " ") + Extensions.System.GenerateRandom(5); // add a token to avoid same name export
			var export = new GlamaholicSharedPlate
			{
				Name = name,
				Items = ItemsGlamourDresser().ToDictionary(
					kp => kp.Key.ToGlamourPlateSlot(),
					kp => new GlamaholicSharedItem
					{
						ItemId = kp.Value.ItemId,
						Stain1 = kp.Value.Stain,
						Stain2 = kp.Value.Stain2,
					})
			};
			return JsonConvert.SerializeObject(export, Formatting.Indented);
		}
	}
	public class GlamaholicSharedPlate
	{
		public string Name { get; set; } = "";
		public Dictionary<GlamourPlateSlot, GlamaholicSharedItem> Items { get; set; } = new();
	}

	public class GlamaholicSharedItem
	{
		public uint ItemId { get; set; }
		public byte Stain1 { get; set; }
		public byte Stain2 { get; set; }
	}
}
