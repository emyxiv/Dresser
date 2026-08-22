
using System.Numerics;

using Dresser.Enums;

namespace Dresser.Interfaces {
    public interface IColorable {

        // SlotIcon Methods
        abstract IColor? ColorSlot0();
        abstract IColor? ColorSlot1();
        abstract bool IsColorableSlot0();
        abstract bool IsColorableSlot1();
        abstract byte Color0Id();
        abstract byte Color1Id();
        abstract void Color0Id(byte value);
        abstract void Color1Id(byte value);

        public ushort ColorCount() {
            if(IsColorableSlot0() && IsColorableSlot1()) return 2;
            if(!IsColorableSlot0() && !IsColorableSlot1()) return 0;
            return 1;
        }
        public ColorSlot MaxColorSlot() {
            if(IsColorableSlot1()) return ColorSlot.Slot1;
            if(IsColorableSlot0()) return ColorSlot.Slot0;
            return ColorSlot.None;

        }

        // helpers
        Vector4? ColorSlot0Vector4() => ColorSlot0()?.ColorVector4();
        Vector4? ColorSlot1Vector4() => ColorSlot1()?.ColorVector4();
    }

}
