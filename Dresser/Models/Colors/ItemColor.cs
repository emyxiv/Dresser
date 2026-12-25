using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Interfaces;

using Lumina.Excel.Sheets;

using Newtonsoft.Json;

namespace Dresser.Models.Colors {
    public class ItemColor(byte stain) : IColor {

        public byte Stain = stain;
		[JsonIgnore]
        public Stain Base => field = PluginServices.DataManager.GetExcelSheet<Stain>().First(s=>s.RowId == Stain);

        public byte Value() => Stain;
        public string Name() => Base.Name.ToString();
        public string NameAlt() => Base.InlineName.ToString();
        public byte SubOrder() => Base.SubOrder;

        public Vector4? ColorVector4()
            => Base.ColorVector4();
        public bool IsMetallic() => Base.IsMetallic;

        public static int PickerColumns() => 12;
        public static byte NoColorValue() => 0;

        public static IColor Zero() => new ItemColor(0);
        public static IColor[] GetData(ColorSlot colorSlot) {
            return [.. GetData2(colorSlot)];
        }
        private static IEnumerable<ItemColor> GetData2(ColorSlot colorSlot) {
            var zzz = PluginServices.DataManager.GetExcelSheet<Stain>()
                .Where(i => i.IsValid())
                .OrderBy(i => i.Shade).ThenBy(i => i.SubOrder);
            return zzz.Select(s=> new ItemColor((byte)s.RowId));
        }
        public static IColor? GetDataByValue(ColorSlot colorSlot, byte value) {
            return GetData2(colorSlot).First(c=>c.Stain == value);
        }
    }
}