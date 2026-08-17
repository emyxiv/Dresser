using System;
using System.Linq;

using Dresser.Enums;
using Dresser.Gui.Components;
using Dresser.Interfaces;

using Lumina.Excel.Sheets;
using Lumina.Extensions;

using Newtonsoft.Json;

namespace Dresser.Models {
	public partial class InventoryGlasses : ISlotable {
        public uint Id;
        public uint Model;


        [JsonIgnore]
        public uint Style;
        [JsonIgnore]
        public uint Icon => this.IconId();

        [JsonIgnore]
        public Glasses? Base {
            get {
                field ??= PluginServices.DataManager.GetExcelSheet<Glasses>().FirstOrNull(h=>h.RowId == this.Id);
                return field;
            }
            private set;
        }

        public static InventoryGlasses Zero => new(0, 0);

        [JsonConstructor]
        public InventoryGlasses() {}
        public InventoryGlasses(Glasses baseGlasses) {
            Id = baseGlasses.RowId;
            Model = baseGlasses.Model;
            Base = baseGlasses;
            // Style = baseGlasses.Style.RowId;
            // Icon = (uint)baseGlasses.Icon;
        }
        public InventoryGlasses(uint id, uint model) {
            Id = id;
            Model = model;
        }


        // ISlotable methods
        uint ISlotable.Id() => Id;
        public ISlotable Clone() => new InventoryGlasses(Id, Model);
        public bool IsAppearanceDifferent(ISlotable? slotable2) {
			if(slotable2 == null) return true;
			if(slotable2 is not InventoryGlasses item2) return true;
			return (Id) != (item2?.Id ?? 0) || (Model) != (item2?.Model ?? 0);
        }

        // IApplicable

        // IIconable methods
        public string? FormattedName() => Base!.Value.Name.ToString();
        public BrowserIndex ToBrowserIndex() => new(Id, "", IconType.InventoryGlasses);
        public uint IconId() => (uint)Base!.Value.Icon;
        public SlotEx? ToSlotEx() => SlotEx.Glasses;
        public bool IsFaddingInBrowser() => false;
        public bool IsValidId() => Base != null && Id > 0;
        [JsonIgnore]
		private static GlassIcon? _glassIcon = null;
        public bool DrawIcon(ref bool isHovered, ref bool isTooltipActive, out bool clickedMiddle, out bool clickedStain, SlotEx? emptySlot = null, Action<IIconable, SlotEx?>? contextAction = null, float sizeMod = 1) {
			_glassIcon ??= new();
            return _glassIcon.DrawIcon(this, ref isHovered, ref isTooltipActive, out clickedMiddle, out clickedStain, emptySlot, contextAction, sizeMod);
        }

        public void DrawIcon() {
			_glassIcon ??= new();
            _glassIcon.DrawIcon(this);
        }


        // other methods
        public static InventoryGlasses? GetDataCurrentById(uint Id) {
            return GetData().FirstOrDefault(h=>h.Id == Id);
        }
        public static InventoryGlasses[] GetData() {
            if(PluginServices.Storage.GlassesList != null) return PluginServices.Storage.GlassesList;

            var glassesSheet = PluginServices.DataManager.GetExcelSheet<Glasses>(PluginServices.DataManager.Language);
            InventoryGlasses[] glassesCollection = [.. glassesSheet.Where(s => s.Name.ByteLength > 0).Select(s => new InventoryGlasses(s))];

            // store in cache
            PluginServices.Storage.GlassesList = glassesCollection;

            return glassesCollection;
        }
    }
}