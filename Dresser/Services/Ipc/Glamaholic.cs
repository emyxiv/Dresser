using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Utility;

using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Gui;
using Dresser.Interop.Agents;
using Dresser.Logic;
using Dresser.Models;

using Newtonsoft.Json;

namespace Dresser.Services.Ipc {
    internal class GlamaholicService : IDisposable {
        private readonly IDalamudPluginInterface _pluginInterface;
        private readonly ICallGateSubscriber<string> _ipcVersion;
        private readonly ICallGateSubscriber<Dictionary<Guid, string>> _listPlates;
        private readonly ICallGateSubscriber<string, bool> _applyImportJson;
        private readonly ICallGateSubscriber<string, Guid?> _createSavedPlate;
        private readonly ICallGateSubscriber<Guid, string?> _getSavedPlate;
		public GlamaholicService(IDalamudPluginInterface pluginInterface) {
            _pluginInterface = pluginInterface;

			_ipcVersion = pluginInterface.GetIpcSubscriber<string>("Glamaholic.IpcVersion");
            _listPlates = pluginInterface.GetIpcSubscriber<Dictionary<Guid, string>>("Glamaholic.ListPlates");
            _applyImportJson = pluginInterface.GetIpcSubscriber<string, bool>("Glamaholic.ApplyImportJson");
            _createSavedPlate = pluginInterface.GetIpcSubscriber<string, Guid?>("Glamaholic.CreateSavedPlate");
            _getSavedPlate = pluginInterface.GetIpcSubscriber<Guid, string?>("Glamaholic.GetSavedPlate");
        }


        public void Dispose() {}

        public string? IpcVersion() {
            try {
                return _ipcVersion.InvokeFunc();
            } catch (Exception e){
                PluginLog.Error(e, "Error on IpcVersion");
            }
            return null;
        }

        public bool IsInitialized() {
            if(!_pluginInterface.InstalledPlugins.Any(x => x.Name == "Glamaholic" && x.IsLoaded)) {
                return false;
            }
            return IpcVersion() != null;
        }

        public bool ApplyPlate(InventoryItemSet set) {
            try {
                return _applyImportJson.InvokeFunc(SetToImportJson(set));
            } catch (Exception e){
                PluginLog.Error(e, "Error on ApplyPlate");
            }
            return false;
        }

        public Guid? ExportTo(InventoryItemSet set, string? name = null) {
            try {
                return _createSavedPlate.InvokeFunc(SetToImportJson(set, name, false));
            } catch (Exception e){
                PluginLog.Error(e, "Error on ExportTo");
            }
            return null;
        }

        public Dictionary<Guid, string> ListPlates() {
            try {
                return _listPlates.InvokeFunc();
            } catch (Exception e){
                PluginLog.Error(e, "Error on ListPlates");
            }
            return [];
        }
        public string? GetSavedPlate(Guid id) {
            try {
                return _getSavedPlate.InvokeFunc(id);
            } catch (Exception e){
                PluginLog.Error(e, "Error on GetSavedPlate");
            }
            return null;
        }



















        public static string SetToText(InventoryItemSet set, string? plateName) {
			var name = (plateName == null ? "" : plateName + " ") + Extensions.System.GenerateRandom(5); // add a token to avoid same name export

			var text = new List<string> {
                name, // Todo: change automated
                "---"
            };
			var itemNames = SetItems(set)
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

		public static string SetToImportJson(InventoryItemSet set, string? plateName = null, bool addRandomAlphanums = true) {
            plateName ??= "";
            if (plateName.IsNullOrEmpty() || addRandomAlphanums) {
                plateName += " " + Extensions.System.GenerateRandom(5);
            }
			var export = new GlamaholicSharedPlate
			{
				Name = plateName,
				Items = SetItems(set).ToDictionary(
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
        public static Dictionary<SlotEx, InventoryItem> SetItems(InventoryItemSet set) {
			return set.Items
				.Select(kp=>(Slot: kp.Key, Item: kp.Value is InventoryItem item ? item : null)) // convert to IventoryItem or null
				.Where(kp=>kp.Item != null) // remove nulls
				.ToDictionary()!; // force not nullable
		}

        public static InventoryItemSet? ImportJsonToSet(string importJson) {
            var sharedPlate = JsonConvert.DeserializeObject<GlamaholicSharedPlate>(importJson);
            return sharedPlate?.ToSet();
        }
	}

	public class GlamaholicSharedPlate
	{
		public string Name { get; set; } = "";
		public Dictionary<GlamourPlateSlot, GlamaholicSharedItem> Items { get; set; } = new();
        public InventoryItemSet ToSet() {
            var set = new InventoryItemSet();
            foreach((var slot, var sharedItem) in Items) {
                set.SetSlot(slot.ToSlotEx(), new InventoryItem(sharedItem.ItemId, sharedItem.Stain1, sharedItem.Stain2));
            }
            return set;
        }
	}

	public class GlamaholicSharedItem
	{
		public uint ItemId { get; set; }
		public byte Stain1 { get; set; }
		public byte Stain2 { get; set; }
	}
}