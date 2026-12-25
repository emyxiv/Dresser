

using System.Linq;
using System.Numerics;

using Dalamud.Bindings.ImGui;

using Dresser.Models;
using Dresser.Services;

using Humanizer;

using Lumina.Excel.Sheets;

namespace Dresser.Gui.Components {
    public partial class SlotIcon {

		public void DrawItemSource(InventoryItem inventoryItem) {
			// Quick config checks
			if (!ConfigurationManager.Config.ShowItemTooltipsSources) return;
			if (ConfigurationManager.Config.ShowItemTooltipsSourcesNotObtained && inventoryItem.IsObtained()) return;

			var item = inventoryItem.Item;
			var sources = item.Sources;
			if (sources == null || sources.Count == 0) return;

			// Deduplicate sources:
			// - Key by (Type, primary cost item id)
			// - For each group keep the source with the lowest total cost (sum of CostItem.Count)
			// Rationale: "same item id" interpreted as the primary cost item's RowId (first cost item), and
			// when multiple cost entries exist compare their total cost and keep the minimal one.
			var deduped = sources
				.Select(s => new {
					Source = s,
					PrimaryCostItemId = s.CostItems?.FirstOrDefault()?.ItemRow?.RowId ?? 0,
					TotalCost = s.CostItems?.Sum(ci => (ci.Count ?? 0)) ?? 0
				})
				.GroupBy(x => (x.Source.Type, x.PrimaryCostItemId))
				.Select(g => g.OrderBy(x => x.TotalCost).ThenBy(x => (x.Source.CostItems?.Count ?? 0)).First().Source);

			// Draw
			ImGui.Text($"Sources:");
			foreach (var itemSource in deduped) {

				// print source type
				ImGui.BulletText($"[{itemSource.RelationshipType.Humanize()}] {itemSource.Type.Humanize()}");

				if(itemSource.RelationshipType == AllaganLib.GameSheets.ItemSources.RelationshipType.DropsFrom) {
					var mapIds = itemSource.MapIds ?? [];

					foreach (var mapId in mapIds) {
						var map = PluginServices.DataManager.Excel.GetSheet<Map>().GetRowOrDefault(mapId);
						if(map == null) continue;

						if (map.Value.TerritoryType.IsValid) {
							var territoryType = map.Value.TerritoryType.Value;
							var contentFinderCondition = territoryType.ContentFinderCondition.Value;
							var name = contentFinderCondition.Name.ToString();
							var icon = contentFinderCondition.ContentType.Value.Icon;
							var texture = PluginServices.TextureProvider.GetFromGameIcon(icon);
							if(texture == null) continue;


							ImGui.SameLine();
							ImGui.Image(texture.GetWrapOrEmpty().Handle, new Vector2(ImGui.GetFontSize()));
							ImGui.SameLine();
							ImGui.Text($"{name}");

						}
					}

				}

				// followed by costs if available
				int costItemCount = 0;
				var costItems = itemSource.CostItems;
				if (costItems != null && costItems.Count != 0) {
					ImGui.SameLine();
					foreach (var costItem in costItems) {
						costItemCount++;
						var icon = costItem.ItemRow.Base.Icon;
						GuiHelpers.GameIcon(icon, new Vector2(ImGui.GetFontSize()));
						if (costItem.Count != null) {
							ImGui.SameLine();
							ImGui.TextColored(Styler.ColorBronze, costItem.Count?.ToString());
						}
						if (costItemCount < costItems.Count) {
							ImGui.SameLine();
						}
					}
				}
			}
		}


        public void DrawUnlockItemHint(InventoryItem? unlockerItem) {
            if(unlockerItem == null) {
                ImGui.TextDisabled("No unlocker item found.");
                return;
            }
            ImGui.TextDisabled("Unlocker item:");

            var b1 = false;
            var b2 = false;
            unlockerItem.DrawIcon(ref b1, ref b2, out _, out _, null, null, 0.3f);
            ImGui.SameLine();
            ImGui.TextColored(Storage.RarityColor(unlockerItem), $"{unlockerItem.FormattedName}");
            // ImGui.Text($"[{unlockerItem.ItemId}]");

            DrawItemSource(unlockerItem);

        }
    }
}