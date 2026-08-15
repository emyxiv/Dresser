using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

using Dalamud.Game;

using Dresser.Enums;
using Dresser.Interfaces;
using Dresser.Logic;

using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Extensions;

namespace Dresser.Models {
	public partial class InventoryHairStyle : IIconable, IColorable {
        public uint Index;
        public ushort Id;
        public uint Icon;


        [JsonIgnore]
        public HairMakeType? Base {
            get {
                field ??= PluginServices.DataManager.GetExcelSheet<HairMakeType>().FirstOrNull(h=>h.RowId == this.Id);
                return field;
            }
            private set;
        }
		[JsonConstructor]
        public InventoryHairStyle() {}
        public InventoryHairStyle(uint index, uint icon, ushort customizeId) {
            Index = index;
            Id = customizeId;
            Icon = icon;


        }
        // public InventoryHairStyle(HairMakeType baseHair) {
        //     // Id = baseHair.RowId;
        //     // Base = baseHair;
        // }

        public uint IndexUint() {
            return Id;
        }

        public string? IndexString() {
            return null;
        }

        IColor? IColorable.ColorSlot0() {
            throw new System.NotImplementedException();
        }

        IColor? IColorable.ColorSlot1() {
            throw new System.NotImplementedException();
        }

        public bool IsColorableSlot0() {
            return true;
        }

        public bool IsColorableSlot1() {
            return true;
        }

        public uint IconId() {
            throw new System.NotImplementedException();
        }

        public SlotEx? ToSlotEx() {
            throw new System.NotImplementedException();
        }

        public bool IsFaddingInBrowser() {
            throw new System.NotImplementedException();
        }

        public bool IsValidId() {
            throw new System.NotImplementedException();
        }


        /// <summary> Obtain available hairstyles via reflection from the Hair sheet for the given subrace and gender. </summary>
        public static InventoryHairStyle[] GetData(byte tribe, byte gender)
        {

            var row = PluginServices.DataManager.GetExcelSheet<RawRow>(ClientLanguage.English, "HairMakeType").GetRow(((uint)tribe - 1) * 2 - 2 + (uint)gender);
            // Unknown30 is the number of available hairstyles.
            var numHairs = row.ReadUInt8Column(30);
            var hairList = new List<InventoryHairStyle>(numHairs);
            // Hairstyles can be found starting at Unknown66.
            for (var i = 0; i < numHairs; ++i)
            {
                // Hairs start at Unknown66.
                var customizeIdx = row.ReadUInt32Column(66 + i * 9);
                if (customizeIdx == uint.MaxValue)
                    continue;

                // Hair Row from CustomizeSheet might not be set in case of unlockable hair.
                if (!PluginServices.DataManager.GetExcelSheet<CharaMakeCustomize>(ClientLanguage.English).TryGetRow(customizeIdx, out var hairRow))
                    hairList.Add(new InventoryHairStyle((uint)i, customizeIdx, 0));
                else if (IconWrapper.IconExists(hairRow.Icon))
                    hairList.Add(new InventoryHairStyle(hairRow.FeatureID, hairRow.Icon, (ushort)hairRow.RowId));
            }

            return [.. hairList.OrderBy(h => h.Index)];
        }
    }
}