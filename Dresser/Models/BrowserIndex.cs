using CsvHelper.Configuration.Attributes;

using Dresser.Interfaces;
using Dresser.Logic;

using System;

namespace Dresser.Models {
	public class BrowserIndex {
		public uint ItemId;
		public string ModPath;
		public IconType IconType;

		public BrowserIndex(uint itemId, string modPath, IconType iconType) {
			ItemId = itemId;
			ModPath = modPath;
			IconType = iconType;
		}

		public static bool operator ==(BrowserIndex? left, BrowserIndex? right) {
			if (ReferenceEquals(left, right))
				return true;
			if (left is null)
				return false;
			if (right is null)
				return false;
			return left.Equals(right);
		}
		public static bool operator !=(BrowserIndex? left, BrowserIndex? right)
			=> !(left == right);
		public override bool Equals(object? obj) {
			if (obj is null)
				return false;
			if (GetType() != obj.GetType())
				return false;
			if (ReferenceEquals(this, obj))
				return true;

			if(obj is BrowserIndex obj2) {
				return ItemId.Equals(obj2.ItemId)
					&& ModPath.Equals(obj2.ModPath)
					&& IconType.Equals(obj2.IconType);
			}
			return false;
		}

		public override string ToString() {
			return (ItemId, ModPath).GetHashCode().ToString();
		}
		public override int GetHashCode()
			=> HashCode.Combine(ItemId, ModPath);
	}

    public enum IconType {
		InventoryItem = 1,
		InventoryGlasses = 2,
		InventoryHairStyle = 3,
	}
}
