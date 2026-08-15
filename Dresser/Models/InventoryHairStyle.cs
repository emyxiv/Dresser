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
    }
}