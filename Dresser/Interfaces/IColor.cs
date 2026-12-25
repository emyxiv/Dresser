
using System.Collections.Generic;
using System.Numerics;

using Dresser.Enums;

namespace Dresser.Interfaces {
    public interface IColor {

        // SlotIcon Method
        abstract string Name();
        abstract string NameAlt();
        abstract byte Value();
        abstract Vector4? ColorVector4();
        abstract bool IsMetallic();

        abstract static IColor? GetDataByValue(ColorSlot colorSlot, byte value);
        abstract static IColor Zero();
        abstract static IColor[] GetData(ColorSlot colorSlot);
        static IEnumerable<T> Gets<T>(ColorSlot colorSlot) where T : IColor {
            // hack method to get T[] into IEnumerable<T> ...
            var colors = new List<T>();

            foreach(var color in T.GetData(colorSlot)) {
                if(color is T a) {
                    colors.Add(a);
                }
            }

            return colors;
        }
        abstract static int PickerColumns();
        abstract static byte NoColorValue();
        byte SubOrder();
    }

}
