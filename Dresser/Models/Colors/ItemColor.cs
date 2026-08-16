using System.Linq;
using System.Numerics;

using Dresser.Extensions;
using Dresser.Interfaces;

using Lumina.Excel.Sheets;

using Newtonsoft.Json;

namespace Dresser.Models.Colors {
    public class ItemColor(byte stain) : IColor {

        public byte Stain = stain;
		[JsonIgnore]
        public Stain Base => field = PluginServices.DataManager.GetExcelSheet<Stain>().First(s=>s.RowId == Stain);

        public Vector4? ColorVector4() {
            return Base.ColorVector4();
        }
    }
}