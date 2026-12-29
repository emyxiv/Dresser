using Dalamud.Interface;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Utility;

using Dresser.Services;

using Dalamud.Bindings.ImGui;

using System;
using System.Collections.Generic;
using System.Numerics;

using Dresser.Logic;
using Dresser.Extensions;

namespace Dresser.Gui.Components {
	internal class GuiHelpers {
		public static bool IconButtonHoldConfirm(FontAwesomeIcon icon, string tooltip, bool isHoldingKey, Vector2 size = default, string hiddenLabel = "") {
			if (!isHoldingKey) ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().DisabledAlpha);
			bool accepting = IconButton(icon, size, hiddenLabel);
			if (!isHoldingKey) ImGui.PopStyleVar();

			Tooltip(tooltip);

			return accepting && isHoldingKey;
		}
		public static bool IconButtonHoldConfirm(FontAwesomeIcon icon, string tooltip, Vector2 size = default, string hiddenLabel = "") =>
			IconButtonHoldConfirm(icon, tooltip, ImGui.GetIO().KeyCtrl && ImGui.GetIO().KeyShift, size, hiddenLabel);


		public static bool IconButtonTooltip(FontAwesomeIcon icon, string tooltip, Vector2 size = default, string hiddenLabel = "") {
			return IconButton(icon: icon, size: size, hiddenLabel: hiddenLabel, tooltip: tooltip);
		}
		public static bool IconButton(FontAwesomeIcon icon, Vector2 size = default, string hiddenLabel = "", string tooltip = "") {
			ImGui.PushFont(UiBuilder.IconFont);
			bool accepting = ImGui.Button((icon.ToIconString() ?? "") + "##" + hiddenLabel, size);
			ImGui.PopFont();
			if (!tooltip.IsNullOrEmpty()) {
				Tooltip(tooltip);
			}
			return accepting;
		}
		public static bool IconToggleButton(FontAwesomeIcon icon, ref bool valueToggled, string hiddenLabel, string tooltip = "", Vector2 size = default) {
			var textColor = ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
			if (!valueToggled) textColor *= new Vector4(1, 1, 1, 0.5f);

			ImGui.PushStyleColor(ImGuiCol.Text, textColor);
			var toggled = IconButton(icon, size, hiddenLabel); //tooltip, , textColor
			ImGui.PopStyleColor();
			if (toggled) valueToggled = !valueToggled;
			Tooltip(tooltip);
			return toggled;
		}


		private static readonly Vector4 invisible = new(1, 1, 1, 0);
		private static readonly Vector4 hoveredAlpha = new(1, 1, 1, 0.7f);
		private static readonly Dictionary<string, bool> IconButtonNoBgHovers = new();
		public static bool IsHovered(string label) => IconButtonNoBgHovers.TryGetValue(label, out bool wasHovered) && wasHovered;
		public static void Hovering(string label, bool isHovering) => IconButtonNoBgHovers[label] = isHovering;

		public static bool IconButtonNoBg(FontAwesomeIcon icon, string hiddenLabel, string tooltip = "", Vector2 size = default, Vector4? textColor = null) {
			return ButtonNoBg((label,h) => IconButton(icon, size, label), hiddenLabel, tooltip, textColor);
		}

		public static void GameImage(UldBundle cropItemId, Vector2 size = default) {
			var z = PluginServices.ImageGuiCrop.GetPart(cropItemId);
			if (z == null) return;
			var pos = ImGui.GetCursorScreenPos();
			ImGui.GetWindowDrawList().AddImage(z.Handle, pos, pos + size);
			ImGui.InvisibleButton($"{pos.GetHashCode()}##spacerButtonGameImage", size);
		}

		public static void GameIcon(uint icon, Vector2 size = default) {
			var z = PluginServices.TextureProvider.GetFromGameIcon(new Dalamud.Interface.Textures.GameIconLookup(icon));
			if (z == null) return;
			var pos = ImGui.GetCursorScreenPos();
			if(size == default) size = z.GetWrapOrEmpty().Size;
			ImGui.GetWindowDrawList().AddImage(z.GetWrapOrEmpty().Handle, pos, pos + size);
			ImGui.InvisibleButton($"{pos.GetHashCode()}##spacerButtonGameIcon", size);
		}
		public static bool GameButton(UldBundle cropItemId, string hiddenLabel, string tooltip = "", Vector2 size = default, Vector4? color = null) {
			var tint = color?? Vector4.One;
			return ButtonNoBg((label, hovered) => {
				var z = PluginServices.ImageGuiCrop.GetPart(cropItemId);
				if (z == null) return false;
				var pos = ImGui.GetCursorScreenPos();
				ImGui.GetWindowDrawList().AddImage(z.Handle, pos, pos + size, Vector2.Zero, Vector2.One,ImGui.ColorConvertFloat4ToU32(hovered ? tint : tint.WithAlpha(0.9f)));
				return ImGui.InvisibleButton(hiddenLabel, size);
			}, hiddenLabel, tooltip, Vector4.Zero);
		}
		public static bool GameIconButtonToggle(uint iconId, ref bool value, string hiddenLabel, string tooltip = "", Vector2 size = default) {
			var iconTexture = PluginServices.TextureProvider.GetFromGameIcon(iconId).GetWrapOrEmpty();
			var pos = ImGui.GetCursorScreenPos();

			var wasHovered = IsHovered(hiddenLabel);
			var iconRounding = size.X * 0.1f;
			var iconSize = size * 0.83f;
			var iconPos = pos + ((size - iconSize) / 2);
			var iconColor = (new Vector4(1)).WithAlpha(wasHovered ? 0.9f : 0.7f);

			var clicked = GameButtonToggleBase(UldBundle.ItemCapNormal, UldBundle.Buddy_HighlightSmall, ref value, hiddenLabel, tooltip, size,Vector4.One,1.2f);

			ImGui.GetWindowDrawList().AddImageRounded(iconTexture.Handle, iconPos, iconPos + iconSize, Vector2.Zero, Vector2.One, ImGui.ColorConvertFloat4ToU32(iconColor), iconRounding);

			return clicked;
		}
		public static bool GameButtonCircleToggle(UldBundle cropCircleBUttonItemId, ref bool value, string hiddenLabel, string tooltip = "", Vector2 size = default)
			=> GameButtonToggle(cropCircleBUttonItemId, UldBundle.CircleLargeHighlight, ref value, hiddenLabel, tooltip, size);
		public static bool GameButtonToggle(UldBundle cropCircleBUttonItemId, UldBundle activeIcon, ref bool value, string hiddenLabel, string tooltip = "", Vector2 size = default, Vector4? color = null)
			=> GameButtonToggleBase(cropCircleBUttonItemId, activeIcon, ref value, hiddenLabel, tooltip, size, color);
		private static bool GameButtonToggleBase(UldBundle cropCircleBUttonItemId, UldBundle activeIcon, ref bool value, string hiddenLabel, string tooltip = "", Vector2 size = default, Vector4? color = null, float highlightThicknessMult = 1.01f) {

			if (value) {
				var activeTexture = PluginServices.ImageGuiCrop.GetPartOrEmpty(activeIcon);
				// var highlightSize = PluginServices.ImageGuiCrop.GetPartOrEmpty(cropCircleBUttonItemId).Size;
				// var activeSize = activeTexture.Size;
				var pos = ImGui.GetCursorScreenPos();

				// var sizeHighlight = highlightSize / activeSize   * size;
				var sizeHighlight = size * highlightThicknessMult;
				var posHighlight = pos - ((sizeHighlight-size) / 2);

				ImGui.GetWindowDrawList().AddImage(activeTexture.Handle, posHighlight, posHighlight + sizeHighlight);
			}
			var accepting = GameButton(cropCircleBUttonItemId, hiddenLabel, tooltip, size, color);
			if (accepting) {
				value = !value;
			}

			return accepting;
		}

		public static bool ButtonNoBg(Func<string,bool, bool> buttonFunc, string hiddenLabel, string tooltip = "", Vector4? textColor = null) {
			var wasHovered = IsHovered(hiddenLabel);
			if(textColor.HasValue) ImGui.PushStyleColor(ImGuiCol.Text, textColor.Value);
			if (wasHovered) ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetStyle().Colors[(int)ImGuiCol.Text] * hoveredAlpha);
			ImGui.PushStyleColor(ImGuiCol.Button, invisible);
			ImGui.PushStyleColor(ImGuiCol.ButtonHovered, invisible);
			ImGui.PushStyleColor(ImGuiCol.ButtonActive, invisible);
			bool accepting = buttonFunc.Invoke(hiddenLabel, wasHovered);
			ImGui.PopStyleColor(3);
			if (wasHovered) ImGui.PopStyleColor();
			if (textColor.HasValue) ImGui.PopStyleColor();

			Hovering(hiddenLabel, ImGui.IsItemHovered());
			Tooltip(tooltip);
			return accepting;
		}
		public static bool TextButtonNoBg(string label, string tooltip = "", Vector4? textColor = null) {
			return ButtonNoBg((lbl, h) => {
				ImGui.Text(lbl.LabelVisibleText());
				return ImGui.IsItemClicked();
			}, label, tooltip, textColor);
		}
		public static bool IconToggleButtonNoBg(FontAwesomeIcon icon, ref bool valueToggled, string hiddenLabel, string tooltip = "", Vector2 size = default) {
			var textColor = ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
			if (!valueToggled) textColor *= new Vector4(1, 1, 1, 0.5f);

			var toggled = IconButtonNoBg(icon, hiddenLabel, tooltip, size, textColor);
			if (toggled) valueToggled = !valueToggled;
			return toggled;
		}



		public static bool TextButtonTooltip(string label, string tooltip, Vector2 size = default) {
			bool accepting = ImGui.Button(label, size);
			Tooltip(tooltip);
			return accepting;
		}
		public static void TextTooltip(string label, string tooltip) {
			ImGui.Text(label);
			Tooltip(tooltip);
		}
		public static void TextDisabledTooltip(string label, string tooltip) {
			ImGui.TextDisabled(label);
			Tooltip(tooltip);
		}

		public static void Icon(FontAwesomeIcon icon, bool enabled = true, Vector4? color = null) {
			string iconText = icon.ToIconString() ?? "";
			int num = 0;
			if (color.HasValue) {
				ImGui.PushStyleColor(ImGuiCol.Text, color.Value);
				num++;
				ImGui.PushStyleColor(ImGuiCol.Text, color.Value);
				num++;
			}

			ImGui.PushFont(UiBuilder.IconFont);
			if (enabled) ImGui.Text(iconText);
			else ImGui.TextDisabled(iconText);
			ImGui.PopFont();
			if (num > 0) {
				ImGui.PopStyleColor(num);
			}
		}
		public enum Font {
			Default,
			Icon, // not game font (fontawesome)
			Mono,

			Title,
			Config,
			Radio,
			Task,
			BubblePlateNumber,

			// alias
			None = Default,
		}
		public static Dictionary<Font, GameFontFamilyAndSize> FontGameFont = new() {
			{Font.Radio,GameFontFamilyAndSize.Axis36 },
			{Font.Title,GameFontFamilyAndSize.TrumpGothic23 },
			{Font.Config,GameFontFamilyAndSize.TrumpGothic23 }, // FontConfigHeaders
			{Font.Task,GameFontFamilyAndSize.TrumpGothic23 },
			{Font.BubblePlateNumber,GameFontFamilyAndSize.TrumpGothic23 },
		};
		public static void CallbackWithFont(Action action, Font font) {
			var fontHandle = FontHandle(font, null);
			fontHandle.Push();
			action.Invoke();
			fontHandle.Pop();
		}
		public static void TextWithFont(string text, Font font) {
			CallbackWithFont(() => ImGui.Text(text), font);
		}
		public static void TextWrappedWithFont(string text, Font font) {
			CallbackWithFont(() => ImGui.TextWrapped(text), font);
		}

		public static IFontHandle FontHandle(Font font, float? size = null,string someText = "") {
			if(font == Font.Icon) return PluginServices.PluginInterface.UiBuilder.IconFontHandle;
			if(font == Font.Mono) return PluginServices.PluginInterface.UiBuilder.MonoFontHandle;


			if (PluginServices.Storage.FontHandles.TryGetValue(font, out var handlePair)) {

				if(handlePair.handle == null) {
					// if borken handle ? remove it (should never happen)
					PluginServices.Storage.FontHandles.Remove(font);
				} else if (handlePair.size == (size ?? 0f)) {
					// if no size change, use it
					return handlePair.handle;
				}
			}

			return SetFont(font,size ?? 0f) ?? PluginServices.PluginInterface.UiBuilder.DefaultFontHandle;
		}

		private static IFontHandle? SetFont(Font font, float? size = null) {
			if (!FontGameFont.TryGetValue(font, out var gameFont)) return null;

			var fontStyle = new GameFontStyle(gameFont);
			if((size?? 0f) > 0f) fontStyle.SizePx = (size ?? 0f) * 0.63f;

			var newFontHandle = PluginServices.PluginInterface.UiBuilder.FontAtlas.NewGameFontHandle(fontStyle);
			PluginServices.Storage.FontHandles[font] = (newFontHandle, size ?? 0f);
			return newFontHandle;
		}

		public static void TextWithFontDrawlist(string text, Font font, Vector4? color = null, float? size = null, Vector2? offset = null) {
			var prevPos = ImGui.GetCursorPos();

			if(offset.HasValue) {
				ImGui.SetCursorPos(prevPos + offset.Value);
			}
			var fontHandle = FontHandle(font, size,text);
			fontHandle.Push();
			if(color.HasValue) ImGui.TextColored(color.Value, text);
			else ImGui.Text(text);
			fontHandle.Pop();
			ImGui.SetCursorPos(prevPos);


			//ImGui.GetWindowDrawList().AddText(
			//	FontToImFontPtr(font),
			//	size,
			//	ImGui.GetCursorScreenPos(),
			//	ImGui.ColorConvertFloat4ToU32(color ?? ImGui.GetStyle().Colors[(int)ImGuiCol.Text]),
			//	text);
		}
		public static void TextRight(string text, float offset = 0) {
			// Careful: use of ImGui.GetContentRegionAvail().X without - WidthMargin()
			offset = ImGui.GetContentRegionAvail().X - offset - ImGui.CalcTextSize(text).X - ImGui.GetStyle().ItemSpacing.X ;
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + offset);
			ImGui.TextUnformatted(text);
		}
		public static void TextCenter(string text, float offset = 0) {
			// Careful: use of ImGui.GetContentRegionAvail().X without - WidthMargin()
			offset = ImGui.GetContentRegionAvail().X * 0.5f - offset - ImGui.CalcTextSize(text).X * 0.5f;
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + offset);
			ImGui.TextUnformatted(text);
		}
		public static Vector2 CalcIconSize(FontAwesomeIcon icon) {
			ImGui.PushFont(UiBuilder.IconFont);
			var size = ImGui.CalcTextSize(icon.ToIconString());
			ImGui.PopFont();
			return size;
		}
		public static void IconTooltip(FontAwesomeIcon icon, string tooltip, bool enabled = true, Vector4? color = null) {
			Icon(icon, enabled, color);
			Tooltip(tooltip);
		}
		public static Vector4 ColorAddHSV(Vector4 color, float h_add, float s_add, float v_add) {

			float h = 0f;
			float s = 0f;
			float v = 0f;
			ImGui.ColorConvertRGBtoHSV(color.X, color.Y, color.Z, ref h, ref s, ref v);
			h += h_add;
			s += s_add;
			v += v_add;
			float r = 0f;
			float g = 0f;
			float b = 0f;
			ImGui.ColorConvertHSVtoRGB(h, s, v, ref r, ref g, ref b);
			return new(r, g, b, color.W);
		}


		public static bool AnyItemTooltiping = false;
		public static void Tooltip(string text) {
			if (!AnyItemTooltiping && !text.IsNullOrWhitespace() && ImGui.IsItemHovered()) {
				AnyItemTooltiping = true;
				ImGui.BeginTooltip();
				ImGui.PushTextWrapPos(ImGui.GetFontSize() * 35.0f);
				ImGui.TextUnformatted(text);
				ImGui.PopTextWrapPos();
				ImGui.EndTooltip();
			} else
				AnyItemTooltiping = false;
		}
		public static void Tooltip(Action action) {
			if (!AnyItemTooltiping && ImGui.IsItemHovered()) {
				AnyItemTooltiping = true;
				ImGui.BeginTooltip();
				ImGui.PushTextWrapPos(ImGui.GetFontSize() * 35.0f);
				action();
				ImGui.EndTooltip();
			} else
				AnyItemTooltiping = false;
		}
		public static void Tooltip(Action action, bool customHoverToggle) {
			if (!AnyItemTooltiping && customHoverToggle) {
				AnyItemTooltiping = true;
				ImGui.BeginTooltip();
				ImGui.PushTextWrapPos(ImGui.GetFontSize() * 35.0f);
				action();
				ImGui.EndTooltip();
			} else
				AnyItemTooltiping = false;
		}


		public static bool ButtonDrawList(string label, Vector2 size, Vector4 colorBg, Vector4 colorBgActive, float rounding, bool active) {

			var drawList = ImGui.GetWindowDrawList();
			var isHovered = IsHovered(label);

			if (active) colorBg = colorBgActive;
			if(!isHovered) colorBg = colorBg.WithAlpha(0.8f);
			var position = ImGui.GetCursorScreenPos();

			drawList.AddRectFilled(position, position + size,ImGui.ColorConvertFloat4ToU32(colorBg), rounding);
			return ImGui.InvisibleButton(label, size);
		}

		/// <summary>
		/// Draws a tri-state checkbox cycling: empty → checkmark (include) → X (exclude) → empty.
		/// Does not use ImSharp. Uses plain ImGui draw list calls.
		/// </summary>
		public static bool DrawTagTriStateCheckbox(string label, ref int state) {
			var currentState = state;

			var pos      = ImGui.GetCursorScreenPos();
			var sz       = ImGui.GetFrameHeight();
			var drawList = ImGui.GetWindowDrawList();

			// Split display text from ImGui ID (## separator)
			var sepIdx  = label.IndexOf("##", StringComparison.Ordinal);
			var display = sepIdx >= 0 ? label[..sepIdx] : label;

			// Invisible button covers the square + spacing + label text
			var labelSize = ImGui.CalcTextSize(display);
			float itemW   = sz + ImGui.GetStyle().ItemInnerSpacing.X + labelSize.X;
			ImGui.InvisibleButton(label, new Vector2(itemW, sz));
			bool clicked = ImGui.IsItemClicked(ImGuiMouseButton.Left);
			bool hovered = ImGui.IsItemHovered();
			bool active  = ImGui.IsItemActive();

			// Checkbox frame
			uint bgCol = active && hovered ? ImGui.GetColorU32(ImGuiCol.FrameBgActive)
			           : hovered           ? ImGui.GetColorU32(ImGuiCol.FrameBgHovered)
			           :                     ImGui.GetColorU32(ImGuiCol.FrameBg);
			var boxMax = pos + new Vector2(sz, sz);
			drawList.AddRectFilled(pos, boxMax, bgCol, ImGui.GetStyle().FrameRounding);
			if(ImGui.GetStyle().FrameBorderSize > 0){
				drawList.AddRect(pos, boxMax, ImGui.GetColorU32(ImGuiCol.Border), ImGui.GetStyle().FrameRounding, ImGui.GetStyle().FrameBorderSize);
			}

			// Symbol
			uint  checkCol  = ImGui.GetColorU32(ImGuiCol.CheckMark);
			float thickness = MathF.Max(sz / 8.0f, 1.5f);

			if (currentState == 1) {
				// Checkmark — direct port of ImGui's RenderCheckMark with matching outer padding
				float pad    = MathF.Max(1f, (float)(int)(sz / 6f));
				var   cmPos  = pos + new Vector2(pad, pad);
				float cmSz   = sz - pad * 2f;
				float thick  = MathF.Max(cmSz / 5f, 1f);
				cmSz  -= thick * 0.5f;
				cmPos += new Vector2(thick * 0.25f, thick * 0.25f);
				float third  = cmSz / 3f;
				float bx     = cmPos.X + third;
				float by     = cmPos.Y + cmSz - third * 0.5f;
				drawList.PathLineTo(new Vector2(cmPos.X,        by - third));
				drawList.PathLineTo(new Vector2(bx,             by));
				drawList.PathLineTo(new Vector2(cmPos.X + cmSz, by - cmSz + third));
				drawList.PathStroke(checkCol, ImDrawFlags.None, thick);
			} else if (currentState == -1) {
				// Cross / X
				float pad = sz / 4.0f;
				drawList.AddLine(pos + new Vector2(pad,      pad),      pos + new Vector2(sz - pad, sz - pad), checkCol, thickness);
				drawList.AddLine(pos + new Vector2(sz - pad, pad),      pos + new Vector2(pad,      sz - pad), checkCol, thickness);
			}

			// Label text
			var textPos = pos + new Vector2(sz + ImGui.GetStyle().ItemInnerSpacing.X, ImGui.GetStyle().FramePadding.Y);
			drawList.AddText(textPos, ImGui.GetColorU32(ImGuiCol.Text), display);

			if (clicked) {
				state = currentState switch { 0 => 1, 1 => -1, _ => 0 };
				return true;
			}
			return false;
		}
	}
}
