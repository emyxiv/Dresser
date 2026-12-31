using Dalamud.Game;
using Dalamud.Utility;

using Dresser;

using Lumina.Excel.Sheets;

using System;
using System.Collections.Generic;
using System.Linq;
using PlateSlot = Dresser.Interop.Agents.GlamourPlateSlot;

namespace Glamaholic {
    public class SavedPlate {
        public string Name { get; set; } = string.Empty;
        public Dictionary<PlateSlot, SavedGlamourItem> Items { get; init; } = new();
        public List<string> Tags { get; } = new();
        public bool FillWithNewEmperor { get; set; } = false;

        public SavedPlate(string name) {
            this.Name = name;
        }

        public SavedPlate Clone() {
            return new SavedPlate(this.Name) {
                Items = this.Items.ToDictionary(entry => entry.Key, entry => entry.Value.Clone()),
            };
        }
    }
    public class SavedGlamourItem {
        public uint ItemId { get; set; }
        public byte Stain1 { get; set; }
        public byte Stain2 { get; set; }

        public SavedGlamourItem Clone() {
            return new SavedGlamourItem() {
                ItemId = this.ItemId,
                Stain1 = this.Stain1,
                Stain2 = this.Stain2
            };
        }

        public override string ToString() {
            return $"SavedGlamourItem(ItemId={ItemId}, Stain1={Stain1}, Stain2={Stain2})";
        }
    }
    internal static class Util {
        internal const uint HqItemOffset = 1_000_000; // The XIV code uses 500,000 but I'll trust this
        internal const uint ItemModifierMod = 500_000;
        internal static uint GetEmperorItemForSlot(PlateSlot slot) {
            switch (slot) {
                case PlateSlot.Head:
                    return 10032;
                case PlateSlot.Body:
                    return 10033;
                case PlateSlot.Hands:
                    return 10034;
                case PlateSlot.Legs:
                    return 10035;
                case PlateSlot.Feet:
                    return 10036;
                case PlateSlot.Ears:
                    return 9293;
                case PlateSlot.Neck:
                    return 9292;
                case PlateSlot.Wrists:
                    return 9294;
                case PlateSlot.RightRing:
                case PlateSlot.LeftRing:
                    return 9295;
                default:
                    return 0;
            }
        }
    }
    internal class DataCache {
        public static int GetNumStainSlots(uint itemId) {
            var (id, kind) = ItemUtil.GetBaseId(itemId);
            return PluginServices.DataManager.GetExcelSheet<Item>(ClientLanguage.English)!.GetRowOrDefault(id)?.DyeCount ?? 0;
        }
        public static HashSet<byte> ValuableStains { get; } = [101, 102, 103]; // Pure White, Jet Black, Pastel Pink
    }
}