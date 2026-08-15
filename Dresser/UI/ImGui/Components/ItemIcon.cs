using AllaganLib.GameSheets.Caches;
using AllaganLib.GameSheets.Model;

using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface;
using Dalamud.Interface.Textures;
using Dalamud.Utility;

using Dresser.Core;
using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Interfaces;
using Dresser.Logic;
using Dresser.Services;
using Dresser.Models;

using Humanizer;

using Lumina.Excel.Sheets;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using static Dresser.Services.Storage;

using InventoryItem = Dresser.Models.InventoryItem;


namespace Dresser.Gui.Components {
	internal class ItemIcon : SlotIcon {

		protected static new void DrawHoverTooltip(IIconable iconable, ISharedImmediateTexture? image, float sizeMod = 1) {
						if(iconable is not InventoryItem item) return;
						var isEquippableByCurrentClass = true;
						var isEquippableByGenderRaceGc = item.Item.CanBeEquipedByPlayedRaceGenderGc();
						var DyeCount = item.Item.Base.DyeCount;

						var isModdedItem = item.IsModded();
						//if(isModdedItem) GuiHelpers.TextWithFontDrawlist("MODDED ITEM\nMODDED ITEM\nMODDED ITEM\nMODDED ITEM\nMODDED ITEM\nMODDED ITEM", GuiHelpers.Font.Title, ModdedItemWatermarkColor, 7f * ImGui.GetFontSize());

						if (image == null && !ConfigurationManager.Config.ShowImagesInBrowser) image = IconWrapper.Get(item);
						DrawImage(image!, item);

						var rarityColor = RarityColor(item.Item);

						// START ICON SIDE
						//
						ImGui.SameLine();
						ImGui.BeginGroup();
						Vector2 textInitPos = ImGui.GetCursorScreenPos();
						ImGui.TextColored(rarityColor, $"{item.FormattedName}");
						var nameSize = ImGui.GetItemRectSize();
						// Glamour Set Outfit indicator
						if (item.Item.IsPartOfGlamourSet()) {
							ImGui.SameLine();
							GuiHelpers.GameImage(UldBundle.ItemDetail_GlamourSetItem, new Vector2(ImGui.GetFontSize()));
						}

						// Modded
						if (isModdedItem) {
							var verticalNameMid = nameSize.Y * 0.55f;

							var draw = ImGui.GetWindowDrawList();
							// strike through the item name
							draw.AddLine(textInitPos + new Vector2(0, verticalNameMid), textInitPos + new Vector2(nameSize.X, verticalNameMid), ImGui.ColorConvertFloat4ToU32(Styler.ModdedItemColor * new Vector4(1, 1, 1, 0.75f)), ImGui.GetFontSize() * 0.15f);

							// add the mod name and version instead of the item name
							ImGui.TextColored(Styler.ModdedItemColor, $"{item.ModName}");
							ImGui.SameLine();
							ImGui.TextColored(Styler.ColorGreyDark, $"{item.ModVersion}");

							// this says if there is a website for the mod, usually for heliosphere mods
							if (!item.ModWebsite.IsNullOrWhitespace()) {
								ImGui.SameLine();
								GuiHelpers.Icon(FontAwesomeIcon.Globe, true, Styler.ColorGood);
							}
						}

						// LINE BREAK

						// level
						ImGui.TextColored(PluginServices.Context.LocalPlayerLevel < item.Item.Base.LevelEquip ? Styler.ColorBad : Styler.ColorGrey, $"\uE06A{item.Item.Base.LevelEquip}");
						// ilvl
						ImGui.SameLine();
						ImGui.TextColored(Styler.ColorGrey, $"\uE033{item.Item.Base.LevelItem.RowId}");
						ImGui.SameLine();
						ImGui.TextColored(Styler.ColorGreyDark, $"[{item.Item.Patch}]");


						// LINE BREAK
						// dyes stains
						DrawStainsTooltip(item, sizeMod);

						// END ICON SIDE
						//
						ImGui.EndGroup();

						// LINE BREAK
						// various debug and id info
						if (ConfigurationManager.Config.IconTooltipShowDev) {
							ImGui.TextColored(Styler.ColorGreyDark, $"[{item.ItemId} - 0x{item.ItemId:X0}] ({item.FormattedType}) [");
							ImGui.SameLine();
							ImGui.TextColored(rarityColor, $"{item.Item.Base.Rarity}");
							ImGui.SameLine();
							ImGui.TextColored(Styler.ColorGreyDark, $"]");

							// LINE BREAK
							ImGui.TextColored(Styler.ColorGreyDark, $"MM: [{item.Item.Base.ModelMain}] {item.Item.ModelMainItemModel()}");
							ImGui.SameLine();
							ImGui.TextColored(Styler.ColorGreyDark, $"MS: [{item.Item.Base.ModelSub}] {item.Item.ModelSubItemModel()}");
						}

						// LINE BREAK
						// mod author
						if (isModdedItem) {

							ImGui.TextColored(Styler.ModdedItemColor, $"by {item.ModAuthor}");
							var modImportTime = item.ModImportTime();
							if(modImportTime != null) {
								ImGui.SameLine();
								ImGui.Text($" imported on [{modImportTime.Value.ToString("dd MMM yyyy")}]");
							}
							if (ConfigurationManager.Config.IconTooltipShowDev) {
								// LINE BREAK
								ImGui.TextColored(Styler.ColorGreyDark, $"[{item.ModModelPath}]");
							}
						}

						// LINE BREAK


						// type of item (body, legs, etc) under the icon
						ImGui.TextColored(Styler.ColorGrey, string.Join(", ",item.Item.EquipSlotCategory?.PossibleSlots.Select(s=>s.Humanize()) ?? []));
						ImGui.SameLine();
						if ((item.Item.EquipSlotCategory?.BlockedSlots.Count?? 0) > 0) {
							ImGui.TextColored(Styler.ColorBad, "Locks: " + string.Join(", ", item.Item.EquipSlotCategory?.BlockedSlots.Select(s => s.Humanize()) ?? []));
						}
						// inventory where the item is if owned (only new line if there is a "Locks")
						ImGui.TextColored(item.IsObtained() ? Styler.ColorBronze : Styler.ColorBad, item.FormattedInventoryCategoryType());

						// job/class allowed
						ImGui.TextColored(isEquippableByCurrentClass ? Styler.ColorGood : Styler.ColorBad, $"{item.Item.Base.ClassJobCategory.Value.Name}");

						// gender/race/gc
						var fitGender = item.Item.EquippableByGender;
						var fitRace = item.Item.EquipRace;
						bool requiresSpecificGender = fitGender != CharacterSex.Both;
						bool requiresSpecificRace = fitRace != CharacterRace.Any;
						bool requiresSpecificGc = item.Item.Base.GrandCompany.RowId != 0;
						if(requiresSpecificGender || requiresSpecificRace || requiresSpecificGc) {
							ImGui.TextColored(isEquippableByGenderRaceGc ? Styler.ColorBronze : Styler.ColorBad, "Fits: ");
						}
						if (requiresSpecificRace) {
							ImGui.SameLine();
							ImGui.TextColored(fitRace == PluginServices.Context.LocalPlayerRace ? Styler.ColorBronze : Styler.ColorBad, fitRace.Humanize());
						}
						if (requiresSpecificGender) {
							ImGui.SameLine();
							GuiHelpers.Icon(fitGender == CharacterSex.Male ? FontAwesomeIcon.Mars : FontAwesomeIcon.Venus, true, fitGender == PluginServices.Context.LocalPlayerGender ? Styler.ColorBronze : Styler.ColorBad);
						}
						if (requiresSpecificGc) {
							ImGui.SameLine();
							ImGui.TextColored(item.Item.Base.GrandCompany.RowId == PluginServices.Context.LocalPlayerGrandCompany?.RowId ? Styler.ColorGood : Styler.ColorBad, item.Item.Base.GrandCompany.Value.Name.ToString());
						}

						DrawTags(item);
						DrawItemSource(item);

						// Acquisition
						//ImGui.Separator();
						//var typEx = (InventoryTypeExtra)item.SortedContainer;
						//switch (typEx) {
						//	case InventoryTypeExtra.RelicVendors:
						//	case InventoryTypeExtra.CalamityVendors:
						//		ImGui.Text($"Buy (vendor) for {item.BuyFromVendorPrice:n0} gil");
						//		break;
						//}

						// Other info
						//if((InventoryTypeExtra)item.SortedContainer == InventoryTypeExtra.CalamityVendors)
						//ImGui.Text($"Buy (vendor) for {item.BuyFromVendorPrice:n0} gil");
						//var zz = item.Item.Vendors;
						//var dd = zz.Select(shop => shop.Name).Distinct().ToList();
						//var dd = zz.SelectMany(shop => shop.ENpcs.Select(n=>(n.Resident?.Singular ?? "Unknown",shop.Name)).Distinct()).Distinct().ToList();
						//ImGui.Text($"Name: {string.Join(",",dd.Select(t=>$"{t.Item1}:{t.Name}"))}");
						//if(Service.ExcelCache.ItemSpecialShopCostLookup.TryGetValue(item.Item.RowId, out var spsi)) {
						//	foreach(var ddqsdq in spsi) {
						//		ImGui.Text($"currency: {ddqsdq}");
						//	}
						//}

						//var currencies
						//foreach ((var it, var currencyIdOfInteres) in Storage.FilterCurrencyIds) {

						//	if (item.Item.ObtainedWithSpecialShopCurrency(currencyIdOfInteres))
						//		ImGui.Text($"currency");
						//}
						//var specialShopCost = item.Item._specialShopCosts.Select(s => $"{s.Item1?.Value?.Name}+({s.Item2})");
						//ImGui.Text($"specialShopCost ({item.Item._specialShopCosts.Count()}): {string.Join(",", specialShopCost)}");
						//zz.
						// TODO: market price

						//ImGui.Text($"Sell for {item.SellToVendorPrice:n0} gil");

		}
		public static void DrawTags(InventoryItem inventoryItem) {
			DrawTags(inventoryItem, true, false, out var _, "iconItem");
		}
		public static bool DrawTags(InventoryItem inventoryItem, bool leadLineBreak, bool interactive, out Tag? clickedTag, string extraLabel) {
			var tags = inventoryItem.Item.Tags();
			return DrawTags(tags, leadLineBreak, interactive, out clickedTag, extraLabel, null);
		}
		public static bool DrawTags(HashSet<Tag> tags, bool leadLineBreak, bool interactive, out Tag? clickedTag, string extraLabel, string? searchTerm) {
			clickedTag = null;
			if (tags == null || tags.Count == 0) return false;
			var isSearchable = searchTerm != null && !searchTerm.IsNullOrWhitespace();

			if (leadLineBreak) ImGui.NewLine();
			try {
				ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0);
				var isFirst = true;
				foreach (var tag in tags) {
					if(!isFirst) ImGui.SameLine();
					isFirst = false;
					var widthAvailable = ImGui.GetContentRegionAvail().X;
					var buttonWidth = ImGui.CalcTextSize(tag.Name).X;

					var hasEnoughSpace = buttonWidth < widthAvailable;
					if (!hasEnoughSpace) {
						ImGui.NewLine();
					}

					var isNameExactMatch = false;
					if (isSearchable && searchTerm != null) isNameExactMatch = tag.NameEquals(searchTerm);
					if (!interactive) ImGui.BeginDisabled();

					bool isButtonClicked = false;
					try {
						if (isSearchable) {
							var buttonBackground = isNameExactMatch ? Styler.ColorGood : ImGui.GetStyle().Colors[(int)ImGuiCol.Button];
							var buttonText = isNameExactMatch ? new Vector4(new Vector3(0f), 1f) : ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
							ImGui.PushStyleColor(ImGuiCol.Button, buttonBackground);
							ImGui.PushStyleColor(ImGuiCol.Text, buttonText);
						}

						isButtonClicked = ImGui.SmallButton($"{tag.Name}##DeleteTagButton##{tag.Id}##{extraLabel}");

					} finally {
						if (isSearchable) ImGui.PopStyleColor(2);
					}


					if (!interactive) {
						ImGui.EndDisabled();
						var isCtrlShiftHeld = ImGui.GetIO().KeyCtrl && ImGui.GetIO().KeyShift;
						if (isCtrlShiftHeld) {
							GuiHelpers.Tooltip("Hold Ctrl + Shift and Click to relive this tag from the item");
						}
					}
					if (interactive && isButtonClicked) {
						clickedTag = tag;
					}
				}
			} finally {
				ImGui.PopStyleVar(1);
			}
			return clickedTag != null;

		}
		public static void DrawItemSource(InventoryItem inventoryItem) {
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
				ImGui.BulletText($"{itemSource.Type.Humanize()}");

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

		public static void DrawStainsTooltip(InventoryItem item, float sizeMod = 1) {

			if (!item.Item.IsDyeable1()) return;
			var stain1 = item.StainEntry;
			if (stain1 == null) return; // should not happen
			var pos1 = ImGui.GetCursorScreenPos();
			var color1 = item.Stain != 0 ? Styler.ColorGoodLight : Styler.ColorGrey;
			ImGui.TextColored(color1, $"{stain1.Value.Name}");
			pos1 += ImGui.GetItemRectSize() + new Vector2(ImGui.GetStyle().ItemSpacing.X * 0.5f, 0);
			DrawStain(stain1.Value.ToItemColor(), 1, sizeMod * 0.75f,out var radius1, ImGui.ColorConvertFloat4ToU32(color1), pos1, false);

			if (!item.Item.IsDyeable2()) return;
			var stain2 = item.Stain2Entry;
			if (stain2 == null) return; // should not happen
			ImGui.SameLine();
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (radius1 * 2) + ImGui.GetStyle().ItemSpacing.X);
			var pos2 = ImGui.GetCursorScreenPos();
			var color2 = item.Stain2 != 0 ? Styler.ColorGoodLight : Styler.ColorGrey;
			ImGui.TextColored(color2, $"{stain2.Value.Name}");

			pos2 += ImGui.GetItemRectSize() + new Vector2(ImGui.GetStyle().ItemSpacing.X * 0.5f, 0);
			DrawStain(stain2.Value.ToItemColor(), 2, sizeMod * 0.75f, out var radius2, ImGui.ColorConvertFloat4ToU32(color2), pos2, false);
			ImGui.SetCursorScreenPos(pos2);
			ImGui.InvisibleButton("##spacelockerStain2##DrawStainsTooltip",new Vector2(radius2*2)); // lock space on the right
		}
	}
}
