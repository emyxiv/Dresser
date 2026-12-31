using Dresser.Extensions;
using Dresser.Models;

using System.Linq;

namespace Glamaholic.Bridge {
    internal static class GlamaholicExtensions {
        public static SavedPlate ToGlamaholicSavedPlate(this InventoryItemSet set) {
            var savedItems = set.Items.Where(kp => kp.Key.IsGlamourPlateSlotAble() && kp.Value != null && kp.Value is InventoryItem && kp.Value.Id() != 0).ToDictionary(kpp => kpp.Key.ToGlamourPlateSlot(), kpp => {
                var savedItem = new SavedGlamourItem();
				if(kpp.Value is InventoryItem item) {
					savedItem.ItemId = item.ItemId;
					savedItem.Stain1 = item.Color0Id();
					savedItem.Stain2 = item.Color0Id();
				}
				return savedItem;
			});
			var plate = new SavedPlate("") {
				Items = savedItems,
			};
			return plate;
        }

        public static InventoryItem FromSavedGlamourItem(SavedGlamourItem item)
			=> InventoryItem.New(item.ItemId,item.Stain1,item.Stain2);

    }
}