
using Dresser.Enums;
using Dresser.Interfaces;

namespace Dresser.Models.DyeHistory {



    public class Entry(SlotEx slot, ColorSlot dyeIndex, ushort dyeIdFrom, ushort dyeIdTo) {
        public SlotEx Slot = slot;
        public ColorSlot DyeIndex = dyeIndex;
        public ushort DyeIdFrom = dyeIdFrom;
        public ushort DyeIdTo = dyeIdTo;


        public IColor StainFrom<T>() where T : IColor {
            return T.GetDataByValue(DyeIndex, (byte)DyeIdFrom) ?? T.Zero();
        }
        public IColor StainTo<T>() where T : IColor {
            return T.GetDataByValue(DyeIndex, (byte)DyeIdTo) ?? T.Zero();
        }


    }
}
