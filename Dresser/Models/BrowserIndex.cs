using CsvHelper.Configuration.Attributes;

using Dresser.Interfaces;
using Dresser.Logic;

using System;

namespace Dresser.Models {
	public class BrowserIndex {
		public uint ItemId;
		public string ModPath;

		public BrowserIndex(uint itemId, string modPath) {
			ItemId = itemId;
			ModPath = modPath;
		}

		public static BrowserIndex Zero => new(0, "");

		public static explicit operator BrowserIndex(InventoryItem item) {
			return new BrowserIndex(item.ItemId, item.ModDirectory ?? "");
		}
		public static BrowserIndex FromIIconable(IIconable item) {
			return new BrowserIndex(item.IndexUint(), item.IndexString() ?? "");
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
			if(obj is IIconable iconable) {
				var obj2 = iconable.ToBrowserIndex();
				return ItemId.Equals(obj2.ItemId)
					&& ModPath.Equals(obj2.ModPath);
			}
			return false;
		}

		public override string ToString() {
			return (ItemId, ModPath).GetHashCode().ToString();
		}
		public override int GetHashCode()
			=> HashCode.Combine(ItemId, ModPath);
	}
}
