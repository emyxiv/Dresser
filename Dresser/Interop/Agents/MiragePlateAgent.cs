using System;
using System.Collections.Generic;
using System.Linq;

using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;

using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Interfaces;
using Dresser.Models;

using FFXIVClientStructs.FFXIV.Client.UI.Agent;

using Glamaholic.Bridge;


namespace Dresser.Interop.Agents {
	internal unsafe class MiragePlateAgent : IDisposable {

		internal unsafe static AgentMiragePrismMiragePlate* PlateAgent => AgentMiragePrismMiragePlate.Instance();
		internal unsafe static AgentMiragePrismPrismBox* PrismBoxAgent => AgentMiragePrismPrismBox.Instance();
		internal unsafe static AgentCabinet* CabinetAgent => AgentCabinet.Instance();


		internal unsafe static bool IsGlamingAtDresser() {


			var isLocked = PluginServices.Condition[ConditionFlag.OccupiedInQuestEvent];

			bool isActiveMiragePrismMiragePlate = false;
			bool isActiveMiragePrismPrismBox = false;
			bool isActiveCabinet = false;

			if (PlateAgent != null)
				isActiveMiragePrismMiragePlate = PlateAgent->IsAgentActive();
			if (PrismBoxAgent != null)
				isActiveMiragePrismPrismBox = PrismBoxAgent->IsAgentActive();
			if (CabinetAgent != null)
				isActiveCabinet = CabinetAgent->IsAgentActive();

			return isLocked && isActiveMiragePrismMiragePlate && (isActiveMiragePrismPrismBox || isActiveCabinet);
		}
		internal unsafe static bool IsAnyPlateSelectionOpen() {
			return PlateAgent->IsAgentActive();
		}

		internal unsafe static ushort? CurrentPlateIndex() {

			var agent = PlateAgent;
			if (agent == null || agent->Data == null) {
				return null;
			}

			var currentPlate = agent->Data->SelectedMiragePlateIndex;
			if (currentPlate >= Offsets.TotalPlates && currentPlate < 0) return null;
			return (ushort)currentPlate;

		}


		internal static unsafe List<PrismBoxCachedItem> DresserContents {
			get => _cachedDresserItems;
		}


		internal static InventoryItemSet CurrentSet() {
			return new InventoryItemSet(CurrentSetItems());
		}
		private static Dictionary<SlotEx, ISlotable?> CurrentSetItems() {

			var items = Enum.GetValues<SlotEx>().ToDictionary(s=>s, s => s.ToZeroItem());
			var currentPlate = Glamaholic.GameFunctions.CurrentPlate;
			if(currentPlate != null) foreach((var s, var glam) in currentPlate) {
				items[s.ToSlotEx()] = GlamaholicExtensions.FromSavedGlamourItem(glam);
			}
			return items!;
		}


		public MiragePlateAgent() {
			PluginServices.Framework.Update += OnFrameworkUpdate;
		}

		public void Dispose() {
			PluginServices.Framework.Update -= OnFrameworkUpdate;
		}


		private static List<PrismBoxCachedItem> _cachedDresserItems = new();
		private static int _dresserItemSlotsUsed = 0;

		private unsafe void OnFrameworkUpdate(IFramework framework) {
			GetPrismBoxContents();
		}
		private unsafe List<PrismBoxCachedItem> GetPrismBoxContents() {
			var agent = AgentMiragePrismPrismBox.Instance();
			if (agent == null)
				return new();

			if (!agent->IsAddonReady() || agent->Data == null)
				return new();

			int usedSlots = agent->Data->UsedSlots;

			List<PrismBoxCachedItem> items = new();
			//PluginLog.Verbose($"refreshing dresser contents");

			_cachedDresserItems.Clear();
			foreach (var item in agent->Data->PrismBoxItems) {
				if (item.ItemId == 0 || item.Slot >= Offsets.TotalBoxSlot)
					continue;

				//PluginLog.Verbose($"PrismBox item: {item.ItemId} {item.Slot}");
				items.Add(new PrismBoxCachedItem {
					Name = item.Name.ToString(),
					Slot = item.Slot,
					ItemId = item.ItemId,
					IconId = item.IconId,
					Stain1 = item.Stains[0],
					Stain2 = item.Stains[1],
				});
			}

			_cachedDresserItems = items;
			_dresserItemSlotsUsed = agent->Data->UsedSlots;

			return items;
		}
	}

	internal struct PrismBoxCachedItem {
		public string Name { get; set; }
		public uint Slot { get; set; }
		public uint ItemId { get; set; }
		public uint IconId { get; set; }
		public byte Stain1 { get; set; }
		public byte Stain2 { get; set; }
	}



	public enum GlamourPlateSlot : uint {
		MainHand = 0,
		OffHand = 1,
		Head = 2,
		Body = 3,
		Hands = 4,
		Legs = 5,
		Feet = 6,
		Ears = 7,
		Neck = 8,
		Wrists = 9,
		RightRing = 10,
		LeftRing = 11,
	}

}
