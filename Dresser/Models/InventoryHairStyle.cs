using System;
using System.Collections.Generic;
using System.Linq;

using Dalamud.Game;

using Dresser.Enums;
using Dresser.Gui.Components;
using Dresser.Interfaces;
using Dresser.Logic;
using Dresser.Models.Colors;

using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Extensions;

using Newtonsoft.Json;

namespace Dresser.Models {
	public partial class InventoryHairStyle : ISlotable, IColorable {
        public uint Index;
        public ushort Id;

        public byte Color0;
        public byte Color1;

        [JsonIgnore]
        public uint Icon;


        [JsonIgnore]
        public CharaMakeCustomize? Base {
            get {
                field ??= PluginServices.DataManager.GetExcelSheet<CharaMakeCustomize>().FirstOrNull(h=>h.RowId == this.Id);
                return field;
            }
            private set;
        }

        public static InventoryHairStyle Zero => new(0, 0, 0);

        [JsonConstructor]
        public InventoryHairStyle() {}


        public InventoryHairStyle(uint index, uint icon, ushort customizeId, byte color1, byte color2) {
            Index = index;
            Id = customizeId;
            Icon = icon;
            Color0 = color1;
            Color1 = color2;
        }
        public InventoryHairStyle(uint index, uint icon, ushort customizeId) : this(index, icon, customizeId, byte.MaxValue, byte.MaxValue) {}

        public InventoryItem? ToItem() {
            var item = this.Base?.HintItem.ValueNullable;
			if (!item.HasValue || item.Value.RowId == 0) return null;

            return new InventoryItem(item.Value.RowId);
        }


        // ISlotable methods
        uint ISlotable.Id() => Id;
        public ISlotable Clone() => new InventoryHairStyle(Index, Icon, Id);
        public bool IsAppearanceDifferent(ISlotable? slotable2) {
			if(slotable2 == null) return true;
			if(slotable2 is not InventoryHairStyle item2) return true;
			return (Id) != (item2?.Id ?? 0) || (Index) != (item2?.Index ?? 0) || (Icon) != (item2?.Icon ?? 0);
        }

        // IApplicable

        // IColorable methods
        public string? FormattedName() => $"Hair {Index}";
        public byte Color0Id() => Color0;
        public byte Color1Id() => Color1;
        public void Color0Id(byte value) => Color0 = value;
        public void Color1Id(byte value) => Color1 = value;
        IColor? IColorable.ColorSlot0() => new HairColor(Color0Id(), false);
        IColor? IColorable.ColorSlot1() => new HairColor(Color1Id(), true);
        public bool IsColorableSlot0() => true;
        public bool IsColorableSlot1() => true;

        // IIconable methods
        public BrowserIndex ToBrowserIndex() => new(Id, "", ToIconType());
        public IconType ToIconType() => IconType.InventoryHairStyle;
        public uint IconId() => this.Icon;
        public SlotEx? ToSlotEx() => SlotEx.HairStyle;
        public bool IsFaddingInBrowser() => false;
        public bool IsValidId() => Id > 0;
        [JsonIgnore]
		private static HairIcon? _hairIcon = null;
        public bool DrawIcon(ref bool isHovered, ref bool isTooltipActive, out bool clickedMiddle, out bool clickedStain, SlotEx? emptySlot = null, Action<IIconable, SlotEx?>? contextAction = null, float sizeMod = 1) {
			_hairIcon ??= new();
            return _hairIcon.DrawIcon(this, ref isHovered, ref isTooltipActive, out clickedMiddle, out clickedStain, emptySlot, contextAction, sizeMod);
        }

        public void DrawIcon() {
			_hairIcon ??= new();
            _hairIcon.DrawIcon(this);
        }


        public static InventoryHairStyle? GetDataCurrentByIndex(uint index) {
            return GetDataCurrent().FirstOrDefault(h=>h.Index == index);
        }
        public static InventoryHairStyle[] GetDataCurrent() {
            var player = PluginServices.Context.LocalPlayer;
            if(player == null) return [];
            var tribe = player.CustomizeData.Tribe;
            var sex = player.CustomizeData.Sex;
            return GetData(tribe, sex);

        }
        // other methods
        public static InventoryHairStyle[] GetData(byte tribe, byte gender) {
            // return existing cache if same as request
            if(    PluginServices.Storage.HairList != null
                && PluginServices.Storage.HairListTribe == tribe
                && PluginServices.Storage.HairListGender == gender
                ) return PluginServices.Storage.HairList;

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

            InventoryHairStyle[] hairListCollection = [.. hairList.OrderBy(h => h.Index)];

            // store in cache
            PluginServices.Storage.HairList = hairListCollection;
            PluginServices.Storage.HairListTribe = tribe;
            PluginServices.Storage.HairListGender = gender;
            return hairListCollection;
        }

    }
}