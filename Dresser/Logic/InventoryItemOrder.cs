using System;
using System.Collections.Generic;
using System.Linq;

using Dresser.Core;
using Dresser.Interfaces;
using Dresser.Models;
using Dresser.Services;


namespace Dresser.Logic {
	public class InventoryItemOrder {

		public static IEnumerable<ISlotable> OrderItems(IEnumerable<ISlotable> items) {
			IOrderedEnumerable<ISlotable>? orderedItems = null;

			foreach((var kind, var direction) in ConfigurationManager.Config.SortOrder!) {

				Func<ISlotable, uint>? sortMethod = kind switch {
					OrderMethod.Level => Level,
					OrderMethod.ItemLevel => ItemLevel,
					OrderMethod.ItemId => ItemId,
					OrderMethod.ItemPatch => ItemPatch,
					OrderMethod.ModImportDate => ModImportDate,
					_ => null,
				};

				if (sortMethod == null) continue;

				if (orderedItems == null) {
					if (direction == OrderDirection.Descending)
						orderedItems = items.OrderByDescending(sortMethod);
					else
						orderedItems = items.OrderBy(sortMethod);

				} else {
					if (direction == OrderDirection.Descending)
						orderedItems = orderedItems.ThenByDescending(sortMethod);
					else
						orderedItems = orderedItems.ThenBy(sortMethod);
				}


			}

			return orderedItems?.ToList() ?? new();
		}
		public static List<(OrderMethod Method, OrderDirection Direction)> Defaults()
			=> new() {
					(OrderMethod.ItemLevel, OrderDirection.Descending),
					(OrderMethod.Level, OrderDirection.Descending),
				};
		public static Dictionary<string, List<(OrderMethod Method, OrderDirection Direction)>> DefaultSets()
		=> new() {
			{"Ilvl & Lvl", new() {
					(OrderMethod.ItemLevel, OrderDirection.Descending),
					(OrderMethod.Level, OrderDirection.Descending),
				} },
			{"Newer first", new() {
					(OrderMethod.ItemPatch, OrderDirection.Descending),
					(OrderMethod.ItemId, OrderDirection.Descending),
				} },
		};




		public enum OrderDirection {
			Descending,
			Ascending,
		}
		public enum OrderMethod {
			Level,
			ItemLevel,
			ItemId,
			ItemPatch,
			ModImportDate,
		}

		private static uint Level(ISlotable s)
			=> s is InventoryItem i ? i.Item.Base.LevelEquip : 0u;
		private static uint ItemLevel(ISlotable s)
			=> s is InventoryItem i ? i.Item.Base.LevelItem.RowId : 0u;
		private static uint ItemId(ISlotable s)
			=> s.Id();
		private static uint ItemPatch(ISlotable s)
			=>  s is InventoryItem i ? (uint)(i.Item.Patch * 100) : 0u;
		private static uint ModImportDate(ISlotable s) {
			DateTime? importTime = null;
			if(s is InventoryItem i) {
				importTime = i.ModImportTime();
			}
			if(importTime == null) return 0;
			var unix = new DateTimeOffset(importTime.Value).ToUnixTimeSeconds();
			return (uint)unix;
		}
	}
}
