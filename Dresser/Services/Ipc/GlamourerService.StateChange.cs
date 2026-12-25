using Dalamud.Game.ClientState.Objects.Types;

using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Logic;
using Dresser.Logic.Ipc.Glamourer;
using Dresser.Models;

using Glamourer.Api.Enums;


using Newtonsoft.Json.Linq;

using Penumbra.GameData.Enums;
using Penumbra.GameData.Structs;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;


namespace Dresser.Services.Ipc {
	internal partial class  GlamourerService{



		// Track last known state to detect external changes
		private JObject? _lastCachedState;
		private readonly object _cacheLock = new object();

		// Track changes initiated by our app to filter them out
		private HashSet<StateChangeType> _pendingLocalChanges = new();

		/// <summary>
		/// Refresh the cached state to match the provided player state.
		/// Call this when switching contexts (e.g., changing plates, opening windows).
		/// </summary>
		public void RefreshCachedState(JObject currentState) {
			PluginLog.Debug("Refreshing cached state");
			try {
				if (currentState != null) {
					lock (_cacheLock) {
						_lastCachedState = (JObject)currentState.DeepClone();
					}
				}
			} catch (Exception e) {
				PluginLog.Error(e, "Failed to refresh cached state");
			}
		}


		private void OnStateChangedWithType(nint gameObjectPtr, StateChangeType changeType) {
			if (gameObjectPtr != PluginServices.Context.LocalPlayerAddress) return; // Only track changes for the local player
			if (!Plugin.GetInstance().CurrentGear.IsOpen) return; // Only track changes when our UI is open, to avoid unnecessary processing

			PluginLog.Debug($"StateChangedWithType: ChangeType: {changeType}");
			if (changeType != StateChangeType.Equip
				&& changeType != StateChangeType.Weapon
				&& changeType != StateChangeType.BonusItem
				&& changeType != StateChangeType.Stains
				&& changeType != StateChangeType.EntireCustomize
				&& changeType != StateChangeType.Parameter
				&& changeType != StateChangeType.Design
				) {
				return;
			}
			PluginLog.Debug($"StateChangedWithType type accepted");


			try {
				// Fetch current state
				var currentState = GetState();
				if (currentState == null) {
					PluginLog.Debug("Could not fetch state for external change");
					return;
				}
				PluginLog.Debug($"StateChangedWithType cache lock");

				lock (_cacheLock) {
					// Check if this change was initiated by our app
					bool isLocalChange = _pendingLocalChanges.Contains(changeType);
					if (isLocalChange) {
						_pendingLocalChanges.Remove(changeType);
						PluginLog.Verbose($"Ignoring local change: {changeType}");
						// Always update cache to stay in sync, even for local changes
						_lastCachedState = (JObject)currentState.DeepClone();
						return;
					}

					// This is an external change - check if state actually changed
					if (HasStateChanged(currentState, changeType)) {
						ProcessExternalStateChange(currentState, changeType);
						_lastCachedState = (JObject)currentState.DeepClone();
					} else {
						// State didn't actually change, just update cache
						_lastCachedState = (JObject)currentState.DeepClone();
					}
				}
			} catch (Exception e) {
				PluginLog.Error(e, $"Error processing state change: {changeType}");
			}
		}

		/// <summary>
		/// Compares current state with cached state to detect actual changes.
		/// </summary>
		private bool HasStateChanged(JObject currentState, StateChangeType changeType) {
			if (_lastCachedState == null) return true;
			try {
				switch (changeType) {
					case StateChangeType.Equip:
						return HasEquipmentChanged(currentState, _lastCachedState);
					case StateChangeType.Weapon:
						return HasWeaponChanged(currentState, _lastCachedState);
					case StateChangeType.Stains:
						return HasStainsChanged(currentState, _lastCachedState);
					case StateChangeType.BonusItem:
						return HasBonusItemChanged(currentState, _lastCachedState);
					case StateChangeType.EntireCustomize:
						return HasHairstyleChanged(currentState, _lastCachedState);
					case StateChangeType.Parameter:
						return HasParameterHairColorChanged(currentState, _lastCachedState);
					case StateChangeType.Design:
						return
						   HasEquipmentChanged(currentState, _lastCachedState)
						|| HasWeaponChanged(currentState, _lastCachedState)
						|| HasStainsChanged(currentState, _lastCachedState)
						|| HasBonusItemChanged(currentState, _lastCachedState)
						|| HasHairstyleChanged(currentState, _lastCachedState)
						|| HasParameterHairColorChanged(currentState, _lastCachedState);

					default:
						return true;
				}
			} catch (Exception e) {
				PluginLog.Debug($"Error comparing states: {e.Message}");
				return true; // Assume changed on error
			}
		}

		private bool HasEquipmentChanged(JObject current, JObject last) {
			var currentEquip = current["Equipment"];
			var lastEquip = last["Equipment"];
			if (currentEquip == null || lastEquip == null) return false;

			foreach (var slot in Enum.GetValues<EquipSlot>()) {
				var slotName = slot.ToString();
				var curr = currentEquip[slotName];
				var prev = lastEquip[slotName];
				if (curr == null) continue;

				if ((ulong?)curr["ItemId"] != (ulong?)prev?["ItemId"] ||
					(byte?)curr["Stain"] != (byte?)prev?["Stain"] ||
					(byte?)curr["Stain2"] != (byte?)prev?["Stain2"]) {
					return true;
				}
			}
			return false;
		}

		private bool HasWeaponChanged(JObject current, JObject last) {
			var currentEquip = current["Equipment"];
			var lastEquip = last["Equipment"];
			if (currentEquip == null || lastEquip == null) return false;

			var mainHandCurr = (ulong?)currentEquip["MainHand"]?["ItemId"] ?? 0;
			var mainHandLast = (ulong?)lastEquip["MainHand"]?["ItemId"] ?? 0;
			var offHandCurr = (ulong?)currentEquip["OffHand"]?["ItemId"] ?? 0;
			var offHandLast = (ulong?)lastEquip["OffHand"]?["ItemId"] ?? 0;

			return mainHandCurr != mainHandLast || offHandCurr != offHandLast;
		}

		private bool HasStainsChanged(JObject current, JObject last) {
			var currentEquip = current["Equipment"];
			var lastEquip = last["Equipment"];
			if (currentEquip == null || lastEquip == null) return false;

			foreach (var slot in Enum.GetValues<EquipSlot>()) {
				var slotName = slot.ToString();
				var curr = currentEquip[slotName];
				var prev = lastEquip[slotName];
				if (curr == null) continue;

				if ((byte?)curr["Stain"] != (byte?)prev?["Stain"] ||
					(byte?)curr["Stain2"] != (byte?)prev?["Stain2"]) {
					return true;
				}
			}
			return false;
		}

		private bool HasBonusItemChanged(JObject current, JObject last) {
			var currentBonus = (ulong?)current["Equipment"]?["BonusItem"]?["BonusId"] ?? 0;
			var lastBonus    = (ulong?)last["Equipment"]?["BonusItem"]?["BonusId"] ?? 0;
			return currentBonus != lastBonus;
		}

		private bool HasHairstyleChanged(JObject current, JObject last) {
			var currentHairstyle                = (ushort?)(current ["Customize"]?["Hairstyle"      ]?["Value"]);
			var lastHairstyle                   = (ushort?)last?    ["Customize"]?["Hairstyle"      ]?["Value"];
			var currenthairColorValue           = (byte?)(current   ["Customize"]?["HairColor"      ]?["Value"]);
			var lasthairColorValue              = (byte?)(last?     ["Customize"]?["HairColor"      ]?["Value"]);
			var currentHighlights               = (byte?)(current   ["Customize"]?["Highlights"     ]?["Value"]);
			var lastHighlights                  = (byte?)(last?     ["Customize"]?["Highlights"     ]?["Value"]);
			var currenthairHighlightsColorValue = (byte?)(current   ["Customize"]?["HighlightsColor"]?["Value"]);
			var lasthairHighlightsColorValue    = (byte?)(last?     ["Customize"]?["HighlightsColor"]?["Value"]);

			return currentHairstyle != lastHairstyle
			    || currenthairColorValue != lasthairColorValue
			    || currentHighlights != lastHighlights
			    || currenthairHighlightsColorValue != lasthairHighlightsColorValue
				;
		}
		private bool HasParameterHairColorChanged(JObject current, JObject last) {
			var curCdi = new Vector4(1);
			var lasCdi = new Vector4(1);
			var curChl = new Vector4(1);
			var lasChl = new Vector4(1);
			curCdi.X = (float?)current!["Parameters"]!["HairDiffuse"]!["Red"] ?? 0.0f;
			lasCdi.X = (float?)last   !["Parameters"]!["HairDiffuse"]!["Red"] ?? 0.0f;
			curCdi.Y = (float?)current!["Parameters"]!["HairDiffuse"]!["Green"] ?? 0.0f;
			lasCdi.Y = (float?)last   !["Parameters"]!["HairDiffuse"]!["Green"] ?? 0.0f;
			curCdi.Z = (float?)current!["Parameters"]!["HairDiffuse"]!["Blue"] ?? 0.0f;
			lasCdi.Z = (float?)last   !["Parameters"]!["HairDiffuse"]!["Blue"] ?? 0.0f;
			curChl.X = (float?)current!["Parameters"]!["HairHighlight"]!["Red"] ?? 0.0f;
			lasChl.X = (float?)last   !["Parameters"]!["HairHighlight"]!["Red"] ?? 0.0f;
			curChl.Y = (float?)current!["Parameters"]!["HairHighlight"]!["Green"] ?? 0.0f;
			lasChl.Y = (float?)last   !["Parameters"]!["HairHighlight"]!["Green"] ?? 0.0f;
			curChl.Z = (float?)current!["Parameters"]!["HairHighlight"]!["Blue"] ?? 0.0f;
			lasChl.Z = (float?)last   !["Parameters"]!["HairHighlight"]!["Blue"] ?? 0.0f;

			return curCdi != lasCdi || curChl != lasChl;
		}

		private void ProcessExternalStateChange(JObject state, StateChangeType changeType) {
			try {
				switch (changeType) {
					case StateChangeType.Equip:
						ProcessEquipChange(state);
						break;
					case StateChangeType.Weapon:
						ProcessWeaponChange(state);
						break;
					case StateChangeType.Stains:
						ProcessStainChange(state);
						break;
					case StateChangeType.BonusItem:
						ProcessBonusItemChange(state);
						break;
					case StateChangeType.EntireCustomize:
						ProcessCustomizeChange(state);
						break;
					case StateChangeType.Parameter:
					case StateChangeType.Design:
						ProcessParametersChange(state);
						break;
				}
			} catch (Exception e) {
				PluginLog.Error(e, $"Error processing {changeType}");
			}
		}

		private void ProcessEquipChange(JObject state) {
			var equipment = state["Equipment"];
			var lastEquipment = _lastCachedState?["Equipment"];

			if (equipment == null || lastEquipment == null) return;

			var changedSlots = GetChangedEquipmentSlots(equipment, lastEquipment);
			if (changedSlots.Count == 0) return;

			PluginLog.Debug("External equipment change detected:");
			foreach (var (slot, itemId, stain, stain2) in changedSlots) {
				PluginLog.Debug($"  {slot}: ItemId={itemId}, Stain={stain}, Stain2={stain2}");
				if (ConfigurationManager.Config.GlamourerChangesReflectedOnDresser) {
					var item = new InventoryItem(itemId, stain, stain2);
					PluginServices.ApplyGearChange.GetCurrentPlate()?.SetSlot(slot, item);
				}
			}
		}

		private List<(SlotEx Slot, uint ItemId, byte Stain, byte Stain2)> GetChangedEquipmentSlots(JToken current, JToken last) {
			var changes = new List<(SlotEx, uint, byte, byte)>();

			foreach (var slot in Enum.GetValues<EquipSlot>()) {
				var slotName = slot.ToString();
				var currentData = current[slotName];
				var lastData = last[slotName];

				if (currentData == null) continue;

				var currentItemId = Design.DesignIdToItemId(((ulong?)currentData["ItemId"]) ?? 0ul, slot);
				var currentStain = (byte?)currentData["Stain"] ?? 0;
				var currentStain2 = (byte?)currentData["Stain2"] ?? 0;


				var lastItemId = Design.DesignIdToItemId(((ulong?)lastData?["ItemId"]) ?? 0ul, slot);
				var lastStain = (byte?)lastData?["Stain"] ?? 0;
				var lastStain2 = (byte?)lastData?["Stain2"] ?? 0;

				// Check if anything changed
				if (currentItemId != lastItemId || currentStain != lastStain || currentStain2 != lastStain2) {
					//PluginLog.Debug($"Detected change in slot {slotName}: ItemId {lastItemId} → {currentItemId}, Stain {lastStain} → {currentStain}, Stain2 {lastStain2} → {currentStain2}");
					var slotEx = slot.ToSlotExOrNull();
					if(slotEx != null) {
						changes.Add((slotEx.Value, currentItemId, currentStain, currentStain2));
					}
				}
			}

			return changes;
		}

		private void ProcessWeaponChange(JObject state) {
			var equipment = state["Equipment"];
			var lastEquipment = _lastCachedState?["Equipment"];

			if (equipment == null || lastEquipment == null) return;

			var mainHandCurr = (ulong?)equipment["MainHand"]?["ItemId"] ?? 0;
			var mainHandLast = (ulong?)lastEquipment["MainHand"]?["ItemId"] ?? 0;
			var offHandCurr = (ulong?)equipment["OffHand"]?["ItemId"] ?? 0;
			var offHandLast = (ulong?)lastEquipment["OffHand"]?["ItemId"] ?? 0;

			if (mainHandCurr == mainHandLast && offHandCurr == offHandLast) return;

			PluginLog.Debug("External weapon change detected:");
			if (mainHandCurr != mainHandLast) {
				PluginLog.Debug($"  MainHand: {mainHandLast} → {mainHandCurr}");
			}
			if (offHandCurr != offHandLast) {
				PluginLog.Debug($"  OffHand: {offHandLast} → {offHandCurr}");
			}
		}

		private void ProcessStainChange(JObject state) {

			var equipment = state["Equipment"];
			var lastEquipment = _lastCachedState?["Equipment"];
			if (equipment == null || lastEquipment == null) return;

			var changedStains = GetChangedStains(equipment, lastEquipment);
			if (changedStains.Count == 0) return;

			PluginLog.Debug("External stain change detected:");
			foreach (var (slot, oldStain, newStain, oldStain2, newStain2) in changedStains) {
				var item = PluginServices.ApplyGearChange.GetCurrentPlate()?.GetSlot(slot) as InventoryItem;
				if (oldStain != newStain) {
					PluginLog.Debug($"  {slot}: Stain {oldStain} → {newStain}");
					if (ConfigurationManager.Config.GlamourerChangesReflectedOnDresser)
						item?.Stain = newStain;
				}
				if (oldStain2 != newStain2) {
					PluginLog.Debug($"  {slot}: Stain2 {oldStain2} → {newStain2}");
					if (ConfigurationManager.Config.GlamourerChangesReflectedOnDresser)
						item?.Stain2 = newStain2;
				}
			}
		}

		private List<(SlotEx Slot, byte OldStain, byte NewStain, byte OldStain2, byte NewStain2)> GetChangedStains(JToken current, JToken last) {
			var changes = new List<(SlotEx, byte, byte, byte, byte)>();

			foreach (var slot in Enum.GetValues<EquipSlot>()) {
				var slotName = slot.ToString();
				var currentData = current[slotName];
				var lastData = last[slotName];

				if (currentData == null) continue;
				var slotEx = slot.ToSlotExOrNull();
				if (slotEx == null) continue;

				var currentStain = (byte?)currentData["Stain"] ?? 0;
				var currentStain2 = (byte?)currentData["Stain2"] ?? 0;
				var lastStain = (byte?)lastData?["Stain"] ?? 0;
				var lastStain2 = (byte?)lastData?["Stain2"] ?? 0;

				if (currentStain != lastStain || currentStain2 != lastStain2) {
					changes.Add((slotEx.Value, lastStain, currentStain, lastStain2, currentStain2));
				}
			}

			return changes;
		}

		private void ProcessBonusItemChange(JObject state) {
			var currentId = (ulong?)state            ["Equipment"]?["BonusItem"]?["BonusId"] ?? 0;
			var lastId    = (ulong?)_lastCachedState?["Equipment"]?["BonusItem"]?["BonusId"] ?? 0;


			if (currentId != lastId) {
				var glasses = Design.StateToGlasses(state);
				PluginServices.ApplyGearChange.GetCurrentPlate()?.SetSlot(SlotEx.Glasses, glasses);
				PluginLog.Debug($"External bonus item change detected: {lastId} → {currentId}");
			}
		}

		private void ProcessCustomizeChange(JObject state) {
			var currentHairstyle                = (ushort?)(state           ["Customize"]?["Hairstyle"      ]?["Value"]);
			var lastHairstyle                   = (ushort?)_lastCachedState?["Customize"]?["Hairstyle"      ]?["Value"];
			var currenthairColorValue           = (byte?)(state             ["Customize"]?["HairColor"      ]?["Value"]);
			var lasthairColorValue              = (byte?)(_lastCachedState? ["Customize"]?["HairColor"      ]?["Value"]);
			var currentHighlights               = (byte?)(state             ["Customize"]?["Highlights"     ]?["Value"]);
			var lastHighlights                  = (byte?)(_lastCachedState? ["Customize"]?["Highlights"     ]?["Value"]);
			var currenthairHighlightsColorValue = (byte?)(state             ["Customize"]?["HighlightsColor"]?["Value"]);
			var lasthairHighlightsColorValue    = (byte?)(_lastCachedState? ["Customize"]?["HighlightsColor"]?["Value"]);

			if (currentHairstyle != lastHairstyle
			    || currenthairColorValue != lasthairColorValue
			    || currentHighlights != lastHighlights
			    || currenthairHighlightsColorValue != lasthairHighlightsColorValue
			) {
				PluginLog.Debug($"External hairstyle change detected: {lastHairstyle} → {currentHairstyle} | hl:{lastHighlights} → {currentHighlights} | c1 {lasthairColorValue} → {currenthairColorValue} | c2 {lasthairHighlightsColorValue} → {currenthairHighlightsColorValue} ");
				var hair = Design.StateToHairStyle(state);
				PluginServices.ApplyGearChange.GetCurrentPlate()?.SetSlot(SlotEx.HairStyle, hair);
			}
		}
		private void ProcessParametersChange(JObject state) {
			var curCdi = new Vector4(1);
			var lasCdi = new Vector4(1);
			var curChl = new Vector4(1);
			var lasChl = new Vector4(1);
			curCdi.X = (float?)state              !["Parameters"]!["HairDiffuse"]!["Red"] ?? 0.0f;
			lasCdi.X = (float?)_lastCachedState   !["Parameters"]!["HairDiffuse"]!["Red"] ?? 0.0f;
			curCdi.Y = (float?)state              !["Parameters"]!["HairDiffuse"]!["Green"] ?? 0.0f;
			lasCdi.Y = (float?)_lastCachedState   !["Parameters"]!["HairDiffuse"]!["Green"] ?? 0.0f;
			curCdi.Z = (float?)state              !["Parameters"]!["HairDiffuse"]!["Blue"] ?? 0.0f;
			lasCdi.Z = (float?)_lastCachedState   !["Parameters"]!["HairDiffuse"]!["Blue"] ?? 0.0f;
			curChl.X = (float?)state              !["Parameters"]!["HairHighlight"]!["Red"] ?? 0.0f;
			lasChl.X = (float?)_lastCachedState   !["Parameters"]!["HairHighlight"]!["Red"] ?? 0.0f;
			curChl.Y = (float?)state              !["Parameters"]!["HairHighlight"]!["Green"] ?? 0.0f;
			lasChl.Y = (float?)_lastCachedState   !["Parameters"]!["HairHighlight"]!["Green"] ?? 0.0f;
			curChl.Z = (float?)state              !["Parameters"]!["HairHighlight"]!["Blue"] ?? 0.0f;
			lasChl.Z = (float?)_lastCachedState   !["Parameters"]!["HairHighlight"]!["Blue"] ?? 0.0f;

			if(curCdi != lasCdi || curChl != lasChl) {
				PluginLog.Debug($"External Parameters change detected: c1 {curCdi} → {lasCdi} | c2:{lasChl} → {curChl}");

			}

		}

		/// <summary>
		/// Mark that we're initiating a local change of this type,
		/// so we can filter it out when the event fires.
		/// </summary>
		private void MarkLocalChange(StateChangeType changeType) {
			lock (_cacheLock) {
				_pendingLocalChanges.Add(changeType);
			}
		}

		/// <summary>
		/// Wraps SetItem to track local changes.
		/// </summary>
		private void SetItemWithTracking(EquipSlot slot, CustomItemId itemId, byte stainId, byte stainId2) {
			PluginLog.Debug("zzzdd 6 15");
			MarkLocalChange(StateChangeType.Equip);
			SetItem(slot, itemId, stainId, stainId2);
		}

		/// <summary>
		/// Wraps SetSet to track local changes.
		/// </summary>
		public void AddSetTracking() {
			MarkLocalChange(StateChangeType.Equip);
			MarkLocalChange(StateChangeType.Stains);
			MarkLocalChange(StateChangeType.Customize);
			MarkLocalChange(StateChangeType.BonusItem);
			MarkLocalChange(StateChangeType.Parameter);
		}
	}
}
