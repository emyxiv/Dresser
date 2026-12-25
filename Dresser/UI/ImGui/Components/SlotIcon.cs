using System;
using System.Numerics;

using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface;
using Dalamud.Interface.Textures;
using Dalamud.Utility;

using Dresser.Enums;
using Dresser.Extensions;
using Dresser.Interfaces;
using Dresser.Logic;
using Dresser.Models;
using Dresser.Models.Colors;
using Dresser.Services;

using static Dresser.Services.Storage;

namespace Dresser.Gui.Components {
	abstract public partial class SlotIcon {

        // some styles
		public static Vector2 IconSize => new Vector2(120) * Styler.IconSizeMultiplier2D;
		public static float DyeBorder => 3 * ConfigurationManager.Config.IconSizeMult;
		public static Vector2 TooltipFramePadding => new Vector2(ImGui.GetFontSize() * 0.2f);
		public static Vector2 TooltipItemSpacing => TooltipFramePadding;



        // logic
		private static bool IsHidingTooltip => PluginServices.KeyState[VirtualKey.MENU] || PluginServices.KeyState[VirtualKey.LMENU] || PluginServices.KeyState[VirtualKey.RMENU];

		public void DrawIcon(IIconable? item) {
			bool __ = false;
			bool ___ = false;
			DrawIcon(item, ref ___, ref __, out var _, out var _);
		}
		public bool DrawIcon(IIconable? item, ref bool isHovered, ref bool isTooltipActive, out bool clickedMiddle, out bool clickedStain, SlotEx? emptySlot = null, Action<IIconable, SlotEx?>? contextAction = null, float sizeMod = 1) {
			clickedMiddle = false;
			clickedStain = false;

			if (PluginServices.Context.LocalPlayer == null
				|| PluginServices.Context.LocalPlayerRace == null
				|| PluginServices.Context.LocalPlayerGender == null
				|| PluginServices.Context.LocalPlayerClass == null
				) return false;


            // if no item, try with the slot, or get an empty InventoryItem
            item ??= emptySlot?.ToZeroItem() ?? Gathering.EmptyItemSlot();

			// item variables
			var image = ConfigurationManager.Config.ShowImagesInBrowser ? IconWrapper.Get(item) : null;
			if (image == null && emptySlot == null) emptySlot = item.ToSlotEx();
			var isApplicable = !item.IsFaddingInBrowser();
			var iconImageFlag = isApplicable ? IconImageFlag.None : IconImageFlag.NotAppliable;

			if (!item.IsValidId())
				image = null;
			var clicked = DrawImage(image, ref isHovered, out clickedMiddle, out clickedStain, iconImageFlag, item, contextAction, emptySlot, sizeMod);
			var isTooltipActive2 = isTooltipActive;

			if (item != null && item.IsValidId() && !IsHidingTooltip)
				GuiHelpers.Tooltip(() => {
					if (isTooltipActive2) return;

					ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, TooltipFramePadding);
					ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, TooltipItemSpacing);

					isTooltipActive2 = true;
					try {
                        DrawHoverTooltip(item, image, sizeMod);
					} catch (Exception ex) {
						PluginLog.Warning($"Error when displaying item ToolTip\n{ex}");
					} finally {
						ImGui.PopStyleVar(2);
					}

				});
			isTooltipActive = isTooltipActive2;



			return clicked;
		}
		protected bool DrawImage(ISharedImmediateTexture image, IIconable item, IconImageFlag iconImageFlag = 0)
		{
			bool __ = false;
			return DrawImage(image, ref __, out var _, out var _, iconImageFlag, item);
		}
		protected bool DrawImage(ISharedImmediateTexture image, ref bool hovering, out bool clickedMiddle, out bool clickedStain, IconImageFlag iconImageFlag, IIconable item,Action<IIconable, SlotEx?>? contextAction = null, SlotEx? emptySlot = null, float sizeMod = 1) {
			ImGui.BeginGroup();
			clickedMiddle = false;
			clickedStain = false;
			var iconSize = IconSize * sizeMod;

			bool wasHovered = hovering;
			var clicked = false;
			ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0);
			try {

				var initialPosition = ImGui.GetCursorPos();
				var draw = ImGui.GetWindowDrawList();
				var capSize = iconSize * new Vector2(1.17f, 1.16f);
				var difference = capSize - iconSize;
				initialPosition += (new Vector2(0, 3f) * ConfigurationManager.Config.IconSizeMult * sizeMod);


				if (image != null) {
					var colorize = !IsHidingTooltip && iconImageFlag.HasFlag(IconImageFlag.NotAppliable) ? Styler.CollectionColorBackground + new Vector4(0, 0, 0, 0.3f) : Vector4.One;
					// ImGui.Image(image.GetWrapOrEmpty().Handle, iconSize, Vector2.Zero, Vector2.One, colorize);
					var pos = ImGui.GetCursorScreenPos();
					ImGui.GetWindowDrawList().AddImageRounded(image.GetWrapOrEmpty().Handle,pos,pos +  iconSize, Vector2.Zero, Vector2.One, ImGui.ColorConvertFloat4ToU32(colorize),iconSize.X * 0.13f);
					ImGui.InvisibleButton($"##invisibleItemIcon##", iconSize);
				} else if (emptySlot != null) {
					var emptySlotInfo = PluginServices.ImageGuiCrop.GetPart(emptySlot.Value);

					// TODO: smaller icons in their slot
					// draw.AddImage(emptySlotInfo.Item1, slotPos, slotPos + slotSize, emptySlotInfo.Item2, emptySlotInfo.Item3);
					if(emptySlotInfo != null) {
						var ddddddddd = ImGui.GetCursorScreenPos();
						ImGui.InvisibleButton("qsdddddsqsdqsd", iconSize);

						var placeholderIconSize = iconSize * 0.75f;
						var placeholderIconOffset = (iconSize - placeholderIconSize) / 2;
						//+(placeholderIconSize / 2)
						draw.AddImage(emptySlotInfo.Handle, ddddddddd + placeholderIconOffset, ddddddddd + placeholderIconOffset + placeholderIconSize);
						//ImGui.Image(emptySlotInfo.Handle, iconSize * 0.5f);
					}
				}

				clicked = ImGui.IsItemClicked();
				clickedMiddle = ImGui.IsItemClicked(ImGuiMouseButton.Middle);
				hovering = ImGui.IsItemHovered();

				if (ImGui.BeginPopupContextItem($"ContextMenuItemIcon##{item.ToBrowserIndex()}##{emptySlot.GetHashCode()}")) {
					contextAction?.Invoke(item, emptySlot);
					ImGui.EndPopup();
				}

                if (item is IColorable colorable && colorable != null) {
                    clickedStain = DrawStains(colorable, sizeMod);
                }

				ImGui.SetCursorPos(initialPosition);
				ImGui.SetCursorPos(ImGui.GetCursorPos() - (difference / 2));

				DrawFavorite(item, sizeMod);

				// item slot
				var itemSlotInfo = PluginServices.ImageGuiCrop.GetPart(UldBundle.MirageSlotNormal);
				if(itemSlotInfo != null) {
					var slotSize = capSize;
					//difference = slotSize - iconSize;
					var slotPos = ImGui.GetCursorScreenPos();
					//var slotPos = ImGui.GetCursorScreenPos() - (difference / 2);
					draw.AddImage(itemSlotInfo.Handle, slotPos, slotPos + slotSize);
				}


				// item cap (but no item cap in glam dresser)
				//ImGui.Image(itemCapInfo.Item1, capSize, itemCapInfo.Item2, itemCapInfo.Item3);
				//var capPos = ImGui.GetCursorScreenPos();
				//draw.AddImage(itemCapInfo.Item1, capPos, capPos + capSize, itemCapInfo.Item2, itemCapInfo.Item3);

				// Hover visual
				if (wasHovered) {
					var itemHoveredInfo = PluginServices.ImageGuiCrop.GetPart(UldBundle.SlotHighlight);
					ImGui.SetCursorPos(initialPosition);
					if(itemHoveredInfo != null && itemSlotInfo != null) {

						var hoverSize = capSize * (itemHoveredInfo.Size.X / itemSlotInfo.Size.X);
						difference = hoverSize - iconSize;

						var hoverPos = ImGui.GetCursorScreenPos() - (difference / 2);
						draw.AddImage(itemHoveredInfo.Handle, hoverPos, hoverPos + hoverSize);
					}
				}
			} catch (Exception ex) {
				PluginLog.Warning($"Error when Drawing item Icon\n{ex}");
			}


			ImGui.PopStyleVar();

			ImGui.EndGroup();
			return clicked;
		}

		private BrowserIndex? _favHovered = null;
		private void DrawFavorite(IIconable item, float sizeMod = 1) {

			var browserIndex = item.ToBrowserIndex();
			var wasHovered = browserIndex == _favHovered;

			var iconSize = IconSize * sizeMod;
			var favSize = iconSize * 0.33f;
			var pos = ImGui.GetCursorScreenPos() + (iconSize * new Vector2(0.1f, 0.1f));

			var isHovered = ImGui.IsMouseHoveringRect(pos, pos + favSize);
			var isClicked = isHovered && ImGui.IsItemClicked();

			UldBundle? icon = null;
			if (wasHovered || isHovered) {
				if (item.IsFavorite()) {
					icon = UldBundle.MiragePrismBox_Heart;
				} else {
					icon = UldBundle.MiragePrismBox_HeartEmpty;
				}
			} else if (item.IsFavorite()) {
				icon = UldBundle.MiragePrismBox_HeartHalf;
			}

			if(icon != null) {
				ImGui.GetWindowDrawList().AddImage(icon.ImageHandle(), pos, pos +  favSize, Vector2.Zero, Vector2.One);
			}



			if (isClicked) {
				item.FavoriteToggle();
			}

			if (isHovered) {
				_favHovered = browserIndex;
			}
			if (!isHovered && wasHovered) {
				_favHovered = null;
			}
		}

		public bool DrawStains(IColorable item, float sizeMod = 1)
		{

			bool wasClicked = false;
			if (!item.IsColorableSlot0()) return wasClicked;
			var stain1 = item.ColorSlot0();
			if(stain1 is HairColor hairColor) {
				if(hairColor.Base == null)
					return wasClicked;
			}
			if(stain1 == null) return wasClicked;
			wasClicked |= DrawStain(stain1, 1, sizeMod);

			if (!item.IsColorableSlot1()) return wasClicked;
			var stain2 = item.ColorSlot1();
			if (stain2 == null) return wasClicked;
			wasClicked |= DrawStain(stain2, 2, sizeMod);
			return wasClicked;
		}
		public bool DrawStain(IColor stain, ushort dyeIndex, float sizeMod = 1)
			=> DrawStain(stain, dyeIndex, sizeMod, out var _, 0xff000000, null, true);
		public bool DrawStain(IColor stain, ushort dyeIndex, float sizeMod, out float radius, uint borderColor, Vector2? pos = null, bool forceSameLineBefore = true) {
			if(forceSameLineBefore) ImGui.SameLine();

			var rowOffset = dyeIndex > 1 ? dyeIndex * 1.75f : 1;

			radius = (ImGui.GetFontSize()) * 0.5f * ConfigurationManager.Config.IconSizeMult * sizeMod;
			if (pos == null) {
				Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
				var x = cursorScreenPos.X - radius - ImGui.GetStyle().ItemSpacing.X;
				var y = cursorScreenPos.Y + (rowOffset * radius);
				pos = new Vector2(x, y);
			} else {
				pos += new Vector2(radius, -radius - (ImGui.GetFontSize() * 0.075f)); // set anchor to bottom left corner
			}
			var color = stain.ColorVector4() ?? Vector4.Zero;

			var draw = ImGui.GetWindowDrawList();
			draw.AddCircleFilled(pos.Value, radius, ImGui.ColorConvertFloat4ToU32(color));
			draw.AddCircle(pos.Value, radius, borderColor, 0, DyeBorder * sizeMod);

			var posSquare = pos.Value - new Vector2(radius);
			var wasClicked = ImGui.IsMouseHoveringRect(posSquare, posSquare + new Vector2(radius * 2)) && ImGui.IsItemClicked();

			if (wasClicked)
				Plugin.GetInstance().GearBrowser.CircleClicked(ColorSlotExtension.ParseFromIndex((byte)dyeIndex));

			return wasClicked;
		}



		virtual protected void DrawHoverTooltip(IIconable iconable, ISharedImmediateTexture? image, float sizeMod = 1) {
            // put the icon first
            if (image == null && !ConfigurationManager.Config.ShowImagesInBrowser) image = IconWrapper.Get(iconable);
            DrawImage(image!, iconable);

			var rarityColor = RarityColor(iconable);

			// START ICON SIDE
			//
			ImGui.SameLine();
			ImGui.BeginGroup();
			Vector2 textInitPos = ImGui.GetCursorScreenPos();
			ImGui.TextColored(rarityColor, $"{iconable.FormattedName()}");
			var nameSize = ImGui.GetItemRectSize();
			// Glamour Set Outfit indicator
			TooltipPartPostTitle(iconable, sizeMod);
			// if(iconable is not InventoryItem item) return;




			// Modded
			var isModdedItem = iconable.IsModdableAndModded();

			//if(isModdedItem) GuiHelpers.TextWithFontDrawlist("MODDED ITEM\nMODDED ITEM\nMODDED ITEM\nMODDED ITEM\nMODDED ITEM\nMODDED ITEM", GuiHelpers.Font.Title, ModdedItemWatermarkColor, 7f * ImGui.GetFontSize());
			if (iconable is IModdable moddable && isModdedItem) {
				var verticalNameMid = nameSize.Y * 0.55f;

				var draw = ImGui.GetWindowDrawList();
				// strike through the item name
				draw.AddLine(textInitPos + new Vector2(0, verticalNameMid), textInitPos + new Vector2(nameSize.X, verticalNameMid), ImGui.ColorConvertFloat4ToU32(Styler.ModdedItemColor * new Vector4(1, 1, 1, 0.75f)), ImGui.GetFontSize() * 0.15f);

				// add the mod name and version instead of the item name
				ImGui.TextColored(Styler.ModdedItemColor, $"{moddable.ModName()}");
				ImGui.SameLine();
				ImGui.TextColored(Styler.ColorGreyDark, $"{moddable.ModVersion()}");

				// this says if there is a website for the mod, usually for heliosphere mods
				if (!moddable.ModWebsite().IsNullOrWhitespace()) {
					ImGui.SameLine();
					GuiHelpers.Icon(FontAwesomeIcon.Globe, true, Styler.ColorGood);
				}
			}

			// LINE BREAK
			TooltipPartIconSide(iconable, sizeMod);
			// END ICON SIDE
			//
			ImGui.EndGroup();



			// LINE BREAK
			// mod author
			if (iconable is IModdable moddable2 && isModdedItem) {

				ImGui.TextColored(Styler.ModdedItemColor, $"by {moddable2.ModAuthor()}");
				var modImportTime = moddable2.ModImportTime();
				if(modImportTime != null) {
					ImGui.SameLine();
					ImGui.Text($" imported on [{modImportTime.Value.ToString("dd MMM yyyy")}]");
				}
				if (ConfigurationManager.Config.IconTooltipShowDev) {
					// LINE BREAK
					ImGui.TextColored(Styler.ColorGreyDark, $"[{moddable2.ModModelPath()}]");
				}
			}

			// LINE BREAK
			TooltipPartBelowIcon(iconable, sizeMod);
		}

        virtual protected void TooltipPartPostTitle(IIconable iconable, float sizeMod){}
        virtual protected void TooltipPartIconSide(IIconable iconable, float sizeMod){}
        virtual protected void TooltipPartBelowIcon(IIconable iconable, float sizeMod){}
    }
	[Flags]
	public enum IconImageFlag {
		None = 0,
		NotAppliable = 1,
	}
}