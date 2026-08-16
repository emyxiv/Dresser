using System;
using System.Collections.Generic;
using System.Linq;

using Dalamud.Utility;

using Dresser.Models;

namespace Dresser.Gui
{
	public partial class GearBrowser
	{
        private static IEnumerable<InventoryHairStyle> GetAndFilterInventoryHairStyles() {
			var items = InventoryHairStyle.GetDataCurrent();

			// handles search
			if (!Search.IsNullOrWhitespace())
				items = [.. items.Where(i =>
					(i.FormattedName() ?? "").Contains(Search, StringComparison.OrdinalIgnoreCase) // search for item name
					)];
			return items;
		}
		private void DrawHairStyles() {
			DrawItems();
		}
	}
}