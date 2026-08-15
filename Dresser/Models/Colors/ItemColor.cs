using System.Numerics;

using Dresser.Extensions;
using Dresser.Interfaces;

using Lumina.Excel.Sheets;

namespace Dresser.Models.Colors {
    public class ItemColor : IColor {

        public Stain Base {get; private set;}
        public ItemColor(Stain stain) {
            Base = stain;
        }

        public Vector4? ColorVector4() {
            return Base.ColorVector4();
        }
    }
}