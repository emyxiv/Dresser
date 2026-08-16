using System.Numerics;

using Dresser.Extensions;
using Dresser.Interfaces;

using Lumina.Excel.Sheets;

namespace Dresser.Models.Colors {
    public class HairColor : IColor {

        public uint Id {get; private set;}
        public HairColor(uint id) {
            Id = id;
        }

        public Vector4? ColorVector4() {
            return Vector4.One;
        }
    }
}