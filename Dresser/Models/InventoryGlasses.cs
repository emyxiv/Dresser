using System;
using System.Linq;

using Dresser.Enums;
using Dresser.Interfaces;

using Lumina.Excel.Sheets;
using Lumina.Extensions;

using Newtonsoft.Json;

namespace Dresser.Models {
	public partial class InventoryGlasses : IIconable {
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



		[JsonConstructor]
        public InventoryGlasses() {}
        public InventoryGlasses(Glasses baseGlasses) {
            Id = baseGlasses.RowId;
            Model = baseGlasses.Model;
            Base = baseGlasses;
            // Style = baseGlasses.Style.RowId;
            // Icon = (uint)baseGlasses.Icon;
        }



        // IIconable methods
        public uint IndexUint()
            => Id;

        public string? IndexString()
            => null;
        public uint IconId() {
            return (uint)Base!.Value.Icon;
        }

        public SlotEx? ToSlotEx() {
            throw new System.NotImplementedException();
        }

        public bool IsFaddingInBrowser() {
            return false;
        }

        public bool IsValidId() {
            return Base != null && Id > 0;
        }

        public bool DrawIcon(ref bool isHovered, ref bool isTooltipActive, out bool clickedMiddle, out bool clickedStain, SlotEx? emptySlot = null, Action<IIconable, SlotEx?>? contextAction = null, float sizeMod = 1) {
            throw new NotImplementedException();
        }

        public void DrawIcon() {
            throw new NotImplementedException();
        }


        // other methods
        public static InventoryGlasses[] GetData() {
            var glassesSheet = PluginServices.DataManager.GetExcelSheet<Glasses>(PluginServices.DataManager.Language);
        return [.. glassesSheet.Where(s => s.Name.ByteLength > 0).Select(s => new InventoryGlasses(s))];
        }
    }
}