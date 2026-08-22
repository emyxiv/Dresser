using System;

namespace Dresser.Enums
{

	public enum ColorSlot : byte {
		Slot0 = 0,
		Slot1 = 1,
		None = byte.MaxValue,
	}
	public static class ColorSlotExtension {
		/// <summary>
		/// Parse ColorIndex from byte shifted by 1 (starting by 1 instead of 0 for ColorSlot)
		/// </summary>
		/// <param name="index">Index starting by 1 (unlike ColorSlot from 0)</param>
		/// <returns></returns>
		public static ColorSlot ParseFromIndex(byte index) {
			if(index == 0) return ColorSlot.None;
			return (ColorSlot)(index -1);
		}
		public static bool IsHigherThan(this ColorSlot value, ColorSlot other) {
			// if same, it's equal, so no higher
			if(value.IsEqual(other))
				return false;

			// special case, if the value is none, consider it higher
			if(value == ColorSlot.None)
				return true;

			// special case, if the other is none, consider it lower
			if(other == ColorSlot.None)
				return false;

			// if both are in normal ranges
			return (byte)value > (byte)other;
		}
		public static bool IsLowerThan(this ColorSlot value, ColorSlot other) {
			if(value.IsEqual(other))
				return false;
			return !IsHigherThan(value, other);
		}
		public static bool IsEqual(this ColorSlot value, ColorSlot other)
			=> value == other;
	}

}
