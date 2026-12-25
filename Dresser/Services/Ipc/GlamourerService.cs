using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin;

using Dresser.Core;
using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Logic;
using Dresser.Logic.Ipc.Glamourer;
using Dresser.Models;

using Glamourer.Api.Enums;
using Glamourer.Api.Helpers;
using Glamourer.Api.IpcSubscribers;

using Lumina.Excel.Sheets;

using Newtonsoft.Json.Linq;

using Penumbra.GameData.Enums;
using Penumbra.GameData.Structs;

namespace Dresser.Services.Ipc {
	internal partial class GlamourerService : IDisposable {


		private const bool EnableAllApply = true;
		private const bool EnableWeaponsApply = true;
		Throttler<Task> _throttler;

		private ApiVersion ApiVersionSubscriber;
		private SetItem SetItemSubscriber;
		private RevertState RevertStateSubscriber;
		private RevertToAutomation RevertToAutomationSubscriber;

		private GetState GetStateSubscriber;
		private ApplyState ApplyStateSubscriber;

		public static EventSubscriber<nint, StateChangeType> StateChangedWithTypeProvider;

		public GlamourerService(IDalamudPluginInterface pluginInterface) {

			// Main
			ApiVersionSubscriber = new ApiVersion(pluginInterface);
			SetItemSubscriber = new SetItem(pluginInterface);
			RevertStateSubscriber = new RevertState(pluginInterface);
			RevertToAutomationSubscriber = new RevertToAutomation(pluginInterface);
			GetStateSubscriber = new GetState(pluginInterface);
			ApplyStateSubscriber = new ApplyState(pluginInterface);
			_throttler = new Throttler<Task>(0);

			// Designs
			_addDesignSubscriber = new AddDesign(pluginInterface);
			_getDesignListSubscriber = new GetDesignList(pluginInterface);
			_getDesignJObjectSubscriber = new GetDesignJObject(pluginInterface);

			// State change
			StateChangedWithTypeProvider = global::Glamourer.Api.IpcSubscribers.StateChangedWithType.Subscriber(pluginInterface);
			StateChangedWithType += OnStateChangedWithType;
		}

		public event Action<nint, StateChangeType> StateChangedWithType {
			add => StateChangedWithTypeProvider.Event += value;
			remove => StateChangedWithTypeProvider.Event -= value;
		}

		public void Dispose() {
			StateChangedWithType -= OnStateChangedWithType;
		}

		public bool IsInitialized() { try { return ApiVersions().Major >= 0; } catch (Exception) { return false; } }
		public (int Major, int Minor) ApiVersions() { try { return ApiVersionSubscriber.Invoke(); } catch (Exception) { return (-1, -1); } }

		public void RevertCharacter(ICharacter? character) { if (character == null) return; try { RevertStateSubscriber.Invoke(character.ObjectIndex); } catch (Exception e) { PluginLog.Error(e, "Failed to contact RevertCharacter"); } }
		public bool RevertToAutomationCharacter(ICharacter? character) { if (character == null) return false; try { return RevertToAutomationSubscriber.Invoke(character.ObjectIndex) == GlamourerApiEc.Success; } catch (Exception e) { PluginLog.Error(e, "Failed to contact RevertToAutomation"); return false; } }

		public JObject? GetState() {
			var index = PluginServices.Context.LocalPlayer?.ObjectIndex;
			if (index == null) return null;

			(GlamourerApiEc response, JObject? charaState) result = GetStateSubscriber.Invoke((int)index);
			if (result.response != GlamourerApiEc.Success) return null;

			if (ConfigurationManager.Config.EnableVerboseGlamourerIpc) {
				PluginLog.Debug($"Executed Glamourer API GetState, received JSON:\n{result.charaState}");
			}

			return result.charaState;
		}
		public Item? GetMainHandItem()
		{
			var state = GetState();
			var equipment = (uint?)(state?["Equipment"]?["MainHand"]?["ItemId"]);
			state?.Remove("Customize");
			state?.Remove("Parameters");

			PluginLog.Debug($"test GetMainHandInfo: {equipment}");

			if (equipment != null)
			{
				return PluginServices.DataManager.GetExcelSheet<Item>().GetRowOrDefault(equipment.Value);
			}

			return null;
		}
		public InventoryItemSet GetSet()
		{
			var set = new InventoryItemSet();
			var state = GetState();
			var equipJson = state?["Equipment"];
			if (equipJson == null) return set;

			foreach (var slot in SlotsEnumExtensions.SlotsExGlamourPlateSlotAble())
			{
				var itemJson = equipJson?[slot.ToPenumbraEquipSlot().ToString()];
				InventoryItem item;

				var itemId = Design.DesignIdToItemId(((ulong?)itemJson?["ItemId"]) ?? 0ul, slot);

				if (itemId == 0) item = InventoryItem.Zero;
				else item = InventoryItem.New(
					itemId,
					((byte?)itemJson?["Stain"]) ?? 0,
					((byte?)itemJson?["Stain2"]) ?? 0
					);

				if (slot == SlotEx.OffHand) {
					var fifif = set.GetSlot(SlotEx.MainHand) as InventoryItem;
					if (fifif != null && !EquipItem.FromOffhand(fifif.Item.Base).Type.AllowsNothing()) {
						continue;
					}
				}

				// PluginLog.Debug($"test GetSet item: {slot.ToPenumbraEquipSlot()}: {itemId} => {item.ItemId}");
				set.SetSlot(slot, item);
			}
			// parse glasses
			var bonusId = (ulong?)(state?["Bonus"]?["Glasses"]?["BonusId"]) ?? 0ul;
			var bonusCustomId = (CustomItemId)bonusId;
			PluginLog.Debug($"bonusCustomId {bonusCustomId} {bonusCustomId.IsBonusItem} {bonusCustomId.SplitBonus.Model.Id} {bonusCustomId.BonusItem.Id} {bonusCustomId.Id}");
			var glasses = InventoryGlasses.GetDataCurrentById(bonusCustomId.BonusItem.Id);
			set.SetSlot(SlotEx.Glasses, glasses);

			// parse hair
			var hairValue           = (ushort?)(state?["Customize"]?["Hairstyle"]?["Value"]) ?? 0;
			var hairColorValue      = (byte?)(state?["Customize"]?["HairColor"]?["Value"]) ?? 0;
			var hairHighlightsValue = (byte?)(state?["Customize"]?["HighlightsColor"]?["Value"]) ?? 0;
			var hair = InventoryHairStyle.GetDataCurrentByIndex(hairValue);
			hair?.Color0Id(hairColorValue);
			hair?.Color1Id(hairHighlightsValue);
			set.SetSlot(SlotEx.HairStyle, hair);


			if (ConfigurationManager.Config.EnableVerboseGlamourerIpc) {
				PluginLog.Debug($"Executed Glamourer GetSet, generated set:");
				foreach((var slot, var item) in set.Items) {
					PluginLog.Debug($"{slot} : {item?.Id() ?? 0} : {item?.FormattedName() ?? "null"}");
				}
			}
			return set;
		}

		private void RecursivelyModifyParam(JToken token, string key, string newValue) {
			if (token.HasValues) {
				foreach (JToken child in token.Children()) {
					RecursivelyModifyParam(child, key, newValue);
				}
			} else if (token.Parent != null && token.ToString() == key) {
				token.Parent[key] = newValue;
			}
		}


		private ulong NothingOrItem(EquipSlot slot, CustomItemId itemId)
		{
				var iid = itemId.Id;
				if (iid == 0) iid = (ulong)Design.NothingId(slot).Id;
				return iid;
		}

		// //////////////////////////////////////
		// Apply stuff
		// //////////////////////////////////////

		private bool ModifyAndSendState(ICharacter character, Func<JObject, JObject?> callback)
		{
			var originalState = GetState();
			if (originalState == null) return false;
			if (!EnableAllApply) return true;

			_throttler.Throttle(() =>
			{
				// PluginLog.Warning($"                         ---        Set State 2     ---                                   \n{new StackTrace()}");
				return PluginServices.Framework.RunOnFrameworkThread(() =>
				{
					var newState = callback.Invoke(originalState);
					if (ConfigurationManager.Config.EnableVerboseGlamourerIpc && newState == null) {
							PluginLog.Debug($"Call to Glamourer API SetState but new state is null, aborting.");
					}

					if(newState == null) return;
					ApplyMetaDataToState(ref newState,[]);
					if (ConfigurationManager.Config.EnableVerboseGlamourerIpc) {
						PluginLog.Debug($"Call to Glamourer API SetState:\n{newState}");
					}
					ApplyStateSubscriber.Invoke(newState, character.ObjectIndex, 0U, ApplyFlag.Equipment |  ApplyFlag.Customization  | ApplyFlag.Once);
				});
			});
			return true;
		}
		private void SetItem(ICharacter character, EquipSlot slot, CustomItemId itemId, byte stainId, byte stainId2) {
			try {
				_throttler.Throttle(() =>
				{

					var equipSlot = (ApiEquipSlot)slot;
					var itemUlong = NothingOrItem(slot, itemId);
					var stainsList =  new List<byte>() {stainId, stainId2};
					if (ConfigurationManager.Config.EnableVerboseGlamourerIpc) {
						PluginLog.Debug($"Scheduled execution on framework thread for Glamourer API SetItem:\n   EquipSlot:{equipSlot}\n   itemUlong:{itemUlong}\n   stainsList:{stainsList}");
					}
					return PluginServices.Framework.RunOnFrameworkThread(() =>
					{
						SetItemSubscriber.Invoke(character.ObjectIndex, equipSlot, itemUlong, stainsList);
					});

				});
			} catch (Exception e) {
				PluginLog.Error(e, "Failed to contact SetItem");
			}
		}
		public bool SetSet(ICharacter character, InventoryItemSet set)
		{

			return ModifyAndSendState(character, state =>
			{

				var backedUpItems = PluginServices.ApplyGearChange.GetBackedUpAppearance();
				Dictionary<EquipSlot, CustomItemId> customItems = new Dictionary<EquipSlot, CustomItemId>();

				foreach (var slot in SlotsEnumExtensions.SlotsExGlamourPlateSlotAble())
				{
					if(!EnableWeaponsApply) if(slot is SlotEx.MainHand or SlotEx.OffHand) continue;
					var slotable = set.GetSlot(slot);

					if (slotable == null || !slotable.IsValidId())
					{
						// some logic for now we make it all 0
						// todo    change null and 0 to nakey/display
						if (ConfigurationManager.Config.CurrentGearDisplayGear)
						{

							slotable = backedUpItems?.GetSlot(slot) ?? slot.ToZeroItem();


							// var ofdsf = (backedUpItems?.Items.Select(p => p.Value?.ItemId ?? 0) ?? new List<uint>());
							// var dddsqsdqs = string.Join(",",(ofdsf));
							// PluginLog.Debug($"choose {item.ItemId} ({dddsqsdqs})");
							// PluginLog.Debug($"choose {item.ItemId} ({backedUpItems?.Items.Count})");
						}
						else
						{
							slotable = slot.ToZeroItem();

						}

					}

					if(slotable is not InventoryItem item) continue;
					// todo, add glasses and hair


					var customeItemIdsForItem = Design.FromInventoryItem(item.Item.Base, slot);
					foreach ((var s,var ci) in customeItemIdsForItem)
					{
						if (!customItems.ContainsKey(s))
						{
							try
							{
								state!["Equipment"]![s.ToString()]!["ItemId"] = NothingOrItem(s, ci).ToString();
								state!["Equipment"]![s.ToString()]!["Apply"] = "true";
								state!["Equipment"]![s.ToString()]!["Stain"] = item.Stain.ToString();
								state!["Equipment"]![s.ToString()]!["Stain2"] = item.Stain2.ToString();
								customItems.Add(s, ci);
							}
							catch (Exception e)
							{
								PluginLog.Error(e, $"Failed create Glamourer entry for {s} ({item.FormattedName})");
							}
						}
					}
				}

				// Set glasses
				var slotableGlasses = set.GetSlot(SlotEx.Glasses);
				if(slotableGlasses is InventoryGlasses glasses) {
					Design.EditStateAddGlasses(ref state, glasses);
				}

				// Set Hair
				var slotableHair = set.GetSlot(SlotEx.HairStyle);
				if(slotableHair is InventoryHairStyle hair) {
					Design.EditStateAddHairStyle(ref state, hair);
				}

				RefreshCachedState(state);
				return state;
			});
		}

		public void SetItem(ICharacter character, InventoryItem item, SlotEx slot)
		{
			if(slot.IsNotGlamourPlateSlotAble()) return;

			// var ss = FullEquipType.AllowsNothing();
			// var equipItems = item.Item.ToCustomItemId(slot);
			// if(equipItem.Value) return false;
			var customItemIds = Design.FromInventoryItem(item.Item.Base, slot);
			if (customItemIds.Count > 1)
			{
				if(!EnableWeaponsApply) if (customItemIds.Any(p => p.Key is EquipSlot.MainHand or EquipSlot.OffHand)) return;
				_throttler.Throttle(() =>
				{
					// PluginLog.Warning($"                         ---        Set State 1     ---                                   \n{new StackTrace()}");
					if(!EnableAllApply) return new Task(()=>{});

					return PluginServices.Framework.RunOnFrameworkThread(() =>
					{
						var items = customItemIds.ToDictionary(f => f.Key, f => f.Value.Item.Id);
						DesignWithMod(character, items);
					});

				});
				return;

				// if (design == null) return GlamourerApiEc.DesignNotFound;
				// ApplyStateSubscriber.Invoke(design, character.ObjectIndex);

			}

			foreach ((var equipSlot, var equipItem) in customItemIds)
			{
				SetItemWithTracking(character, equipSlot, equipItem, item.Stain, item.Stain2);
			}
			return;
		}

		public void SetGlasses(ICharacter character, InventoryGlasses glasses) {
			ModifyAndSendState(character, state => {
				try {
					Design.EditStateAddGlasses(ref state, glasses);
				} catch (Exception e) {
					PluginLog.Error(e, $"Failed create Glamourer entry for {SlotEx.Glasses} ({glasses.Id})");
				}

				return state;
			});
		}
		public void SetHairStyle(ICharacter character, InventoryHairStyle hair) {
			ModifyAndSendState(character, state => {
				try {
					Design.EditStateAddHairStyle(ref state, hair);
				} catch (Exception e) {
					PluginLog.Error(e, $"Failed create Glamourer entry for {SlotEx.HairStyle} ({hair.Id}, {hair.Index})");
				}

				return state;
			});
		}



		public enum MetaData {
			Hat,
			Visor,
			Weapon,
		}
		public bool SetMetaData(ICharacter character, MetaData metaData, bool? forceState = null) {
			return SetMetaData(character, new() { { metaData, forceState } });
		}
		public bool? GetMetaData(MetaData metaData) {
			var state = GetState();
			if (state == null) return null;

			var showFieldName = metaData == MetaData.Visor ? "IsToggled" : "Show";
			return (bool?)state?["Equipment"]?[metaData.ToString()]?[showFieldName];
		}

		public bool SetMetaData(ICharacter character, Dictionary<MetaData, bool?> metaDataStates) {

			return ModifyAndSendState(character, state =>
			{
				// RecursivelyModifyParam(state, "Apply", "true");
				ApplyMetaDataToState(ref state, metaDataStates);

				return state;
			});

		}
		private void ApplyMetaDataToState(ref JObject state, Dictionary<MetaData, bool?> metaDataStates)
		{
			metaDataStates = metaDataStates.Count != 0 ?  metaDataStates : new Dictionary<MetaData, bool?>()
			{
				{MetaData.Weapon, ConfigurationManager.Config.CurrentGearDisplayWeapon},
				{MetaData.Hat, ConfigurationManager.Config.CurrentGearDisplayHat},
				{MetaData.Visor, ConfigurationManager.Config.CurrentGearDisplayVisor},
			};

			foreach ((var metaData, var forceState) in metaDataStates) {

				var showFieldName = metaData == MetaData.Visor ? "IsToggled" : "Show";
				var newValue = forceState ?? !(((bool?)state?["Equipment"]?[metaData.ToString()]?[showFieldName]) ?? false);
				try {
					state!["Equipment"]![metaData.ToString()]![showFieldName] = newValue ? "true" : "false";
					// state!["Equipment"]![metaData.ToString()]!["Apply"] = "true";
				} catch (Exception e) {
					PluginLog.Error(e, $"Failed create Glamourer entry for {metaData}");
				}
			}
		}

		public bool DesignWithMod(ICharacter character, Dictionary<EquipSlot,uint> items)
		{
			// return false;
			return ModifyAndSendState(character, state =>
			{
				// RecursivelyModifyParam(state!, "Apply", "true");

				foreach ((var slot, var itemId) in items)
				{
					try {
						// PluginLog.Debug($"test DesignWithMod {slot.ToString()} =| {state!["Equipment"]![slot.ToString()]!["ItemId"]}");
						state!["Equipment"]![slot.ToString()]!["ItemId"] = itemId.ToString();
						// state!["Equipment"]![slot.ToString()]!["Apply"] = "true";
						// PluginLog.Debug($"TO   DesignWithMod {slot.ToString()} => {itemId}");
						// PluginLog.Debug($"TO   DesignWithMod {slot.ToString()} => {state!["Equipment"]![slot.ToString()]!["ItemId"]}");
					} catch (Exception e) {
						PluginLog.Error(e, $"Failed create Glamourer entry for {slot} ({itemId})");
					}
				}
				return state;
			});
		}
		public (byte Tribe, byte Sex) GetLocalPlayerTribeSexe() {
			var state = this.GetState();

			return (
				(byte?)(state?["Customize"]?["Clan"]?["Value"]) ?? PluginServices.Context.LocalPlayer?.CustomizeData.Tribe ?? 0,
				(byte?)(state?["Customize"]?["Gender"]?["Value"]) ?? PluginServices.Context.LocalPlayer?.CustomizeData.Sex ?? 0
			);

		}
	}
}
