using System;
using System.Linq;
using System.Numerics;

using Dresser.Interfaces;
using Dresser.Logic;
using Dresser.Models;
using Dresser.Gui.Components;

using Dalamud.Bindings.ImGui;
using System.Collections.Generic;

namespace Dresser.Gui
{
	public partial class GearBrowser
	{
		public static ISlotable? SelectedInventoryItem {
			get{
				var selectedItemCurrentGear = CurrentGear.SelectedInventoryItem();
				if (selectedItemCurrentGear == null) return null;
				return Items?.Where(i => (i as IApplicable).ToBrowserIndex() == selectedItemCurrentGear.ToBrowserIndex()).FirstOrDefault();
			}
		}

		public int RowSize = 1;
		public int? HoveredIncrement = null;
		public int? HotkeyNextSelect = null;
		public void DrawItems(IEnumerable<ISlotable>? slotables, int slotablesCount) {
			Styler.PushStyleCollection();
			Vector2 available = ImGui.GetContentRegionAvail();
			var isSidebarFitting = available.X > (ImGui.GetFontSize() * 25);
			if (ConfigurationManager.Config.GearBrowserSideBarHide) isSidebarFitting = false;
			if (ConfigurationManager.Config.GearBrowserDisplayMode == DisplayMode.Vertical) isSidebarFitting = false;

			var sidebarPercent = ConfigurationManager.Config.GearBrowserSideBarSizePercent;

			var maxIcons = 1;
			if (isSidebarFitting) {
				maxIcons = (int)(((available.X * (1-sidebarPercent) )/ ItemIcon.IconSize.X));
			} else {
				maxIcons = int.Clamp(maxIcons-1,1,int.MaxValue);
			}

			RowSize = maxIcons;
			float widthAdjusted;

			// Calculate Gear slot frame width
			if (isSidebarFitting) {
				widthAdjusted =
					((maxIcons) * ItemIcon.IconSize.X)
					// +((ImGui.GetStyle().WindowPadding.X ) * 2)
					+ ((ImGui.GetStyle().ScrollbarSize) * 1)
					+ ((ImGui.GetStyle().ItemSpacing.X) * (maxIcons - 1))
					// +((ImGui.GetStyle().FramePadding.X *2 ) * (maxIcons-1))
					+ (ImGui.GetStyle().FramePadding.X * 2);

			} else {
				widthAdjusted = available.X;
			}

			var itemChildFrameSize = new Vector2(widthAdjusted, available.Y);
			ImGui.BeginChildFrame(76,  itemChildFrameSize);
			var outerDrawlist = ImGui.GetWindowDrawList();

			var itemInnerChildFramePos = ImGui.GetWindowPos();

			var shadowHeightTop = 35f * ConfigurationManager.Config.IconSizeMult;
			var shadowHeightBot = 22f * ConfigurationManager.Config.IconSizeMult;
			var paddingSize = new Vector2(0);

			var gradientTopMin = itemInnerChildFramePos - paddingSize;
			var gradientTopMax = new Vector2(itemInnerChildFramePos.X + widthAdjusted , itemInnerChildFramePos.Y + shadowHeightTop) + paddingSize;

			var gradientBotMin = new Vector2(itemInnerChildFramePos.X,                                    itemInnerChildFramePos.Y + itemChildFrameSize.Y - shadowHeightBot);
			var gradientBotMax = new Vector2(itemInnerChildFramePos.X + widthAdjusted , itemInnerChildFramePos.Y + itemChildFrameSize.Y);
			var mustShowTopShadow = ImGui.GetScrollY() > 0;
			var mustShowBotShadow = ImGui.GetScrollY() < ImGui.GetScrollMaxY();


			BrowserIndex? selectedItemHash = SelectedInventoryItem?.ToBrowserIndex();
			if (slotables != null && slotablesCount > 0)
				try {

					bool isTooltipActive = false;
					var i = 0;
					var r = 0;
					bool rowSizeChecked = false;
					bool hotkeySelected = false;

					foreach (var item in slotables) {

						// icon
						var itemHash = item.ToBrowserIndex();
						bool isHovered = itemHash == HoveredItem;
						bool wasHovered = isHovered;

						var selectedInCurrentGear = itemHash == selectedItemHash;
						if (selectedInCurrentGear) HoveredIncrement = i;
						isHovered |= selectedInCurrentGear;
						var iconClicked = item.DrawIcon(ref isHovered, ref isTooltipActive, out bool clickedMiddle, out bool clickedStain, null, ContextMenuBrowser);
						var hoverDown = !selectedInCurrentGear && isHovered && (ImGui.GetIO().KeyCtrl || ImGui.GetIO().MouseDown[(int)ImGuiMouseButton.Left]);

						if (JustRecomputed && selectedInCurrentGear) ImGui.SetScrollHereY();
						if (isHovered)
							HoveredItem = itemHash;
						else if (!isHovered && wasHovered)
							HoveredItem = null;

						// execute when clicked
						if (iconClicked || hoverDown) {
							PluginServices.ApplyGearChange.ExecuteBrowserItem(item);
						}
						if(HotkeyNextSelect == i && !hotkeySelected) {
							PluginServices.ApplyGearChange.ExecuteBrowserItem(item);
							hotkeySelected = true;
							HotkeyNextSelect = null;
							ImGui.SetScrollHereY();
						}

						// break row if sidebar
						if (isSidebarFitting) {
							r++;
							if (r >= maxIcons) {
								r = 0;
							} else ImGui.SameLine();

						}
						// break row if no sidebar
						else {
							ImGui.SameLine();
							if (ImGui.GetContentRegionAvail().X < ItemIcon.IconSize.X) {
								if (!rowSizeChecked) {
									rowSizeChecked = true;
									RowSize = i + 1;
								}
								ImGui.NewLine();
							}
						}

						i++;
					}
				} catch (Exception ex) {
					PluginLog.Error(ex.ToString());
				}
			else {
				var message = "No item found.\nThe filters may be too strong, or you may need to open various inventories(e.g. retainers, Glamour Dresser, Armoire) to populate the item memory with your belongings.";
				if (SelectedSlot == null) message = "No slot selected.\nStart looking for items by selecting a slot (e.g. chest or legs) in Plate Creation window.";
				ImGui.BeginDisabled();
				ImGui.TextWrapped($"{message}");
				ImGui.EndDisabled();
			}

			JustRecomputed = false;

			// add a top shadow if we are not at the top
			if(mustShowTopShadow) {
				outerDrawlist.AddRectFilledMultiColor(gradientTopMin, gradientTopMax,
					ImGui.ColorConvertFloat4ToU32(new(new Vector3(0f), 0.85f)),
					ImGui.ColorConvertFloat4ToU32(new(new Vector3(0f), 0.85f)),
					ImGui.ColorConvertFloat4ToU32(new(new Vector3(0f), 0)),
					ImGui.ColorConvertFloat4ToU32(new(new Vector3(0f), 0))
					);
			}
			// add a bottom shadow if we are not at the bottom
			if(mustShowBotShadow) {
				outerDrawlist.AddRectFilledMultiColor(gradientBotMin, gradientBotMax,
					ImGui.ColorConvertFloat4ToU32(new(new Vector3(0f), 0)),
					ImGui.ColorConvertFloat4ToU32(new(new Vector3(0f), 0)),
					ImGui.ColorConvertFloat4ToU32(new(new Vector3(0f), 0.85f)),
					ImGui.ColorConvertFloat4ToU32(new(new Vector3(0f), 0.85f))
					);
			}

			ImGui.EndChildFrame();
			Styler.PopStyleCollection();
		}

	}
}