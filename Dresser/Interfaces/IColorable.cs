
using System.Numerics;

namespace Dresser.Interfaces {
    internal interface IColorable {

        // SlotIcon Methods
        abstract IColor? ColorSlot0();
        abstract IColor? ColorSlot1();
        abstract bool IsColorableSlot0();
        abstract bool IsColorableSlot1();

        // helpers
        Vector4? ColorSlot0Vector4() => ColorSlot0()?.ColorVector4();
        Vector4? ColorSlot1Vector4() => ColorSlot1()?.ColorVector4();
    }

}
