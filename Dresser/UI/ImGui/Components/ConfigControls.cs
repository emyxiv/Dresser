using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Utility;

using Dresser.Core;
using Dresser.Extensions;
using Dresser.Services;

using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace Dresser.Gui.Components {
	internal class ConfigControls {
		public static bool ConfigColorVecot4(string propertyName, string label)
			=> ConfigColorVecot4(propertyName, label, "", ImGuiColorEditFlags.None, null);
		public static bool ConfigColorVecot4(string propertyName, string label, Action<Vector4>? onChanged)
			=> ConfigColorVecot4(propertyName, label, "", ImGuiColorEditFlags.None, onChanged);
		public static bool ConfigColorVecot4(string propertyName, string label, string description = "", ImGuiColorEditFlags imguiColorEditFlag = ImGuiColorEditFlags.None, Action<Vector4>? onChanged = null) {

			var fieldInfo = typeof(Configuration).GetField(propertyName);
			if (fieldInfo == null) return false;
			var colGet = fieldInfo?.GetValue(ConfigurationManager.Config);
			if (colGet == null || colGet.GetType() != typeof(Vector4)) return false;
			var color = (Vector4)colGet;
			var originalColor = color;

			color = ImGuiComponents.ColorPickerWithPalette(propertyName.GetHashCode(), label, color, ImGuiColorEditFlags.AlphaBar | ImGuiColorEditFlags.AlphaPreview | ImGuiColorEditFlags.AlphaPreviewHalf | imguiColorEditFlag);
			ImGui.SameLine();
			GuiHelpers.TextTooltip(label, description);
			ImGui.SameLine();
			if (GuiHelpers.IconButtonNoBg(FontAwesomeIcon.Undo, $"{label}##Delay 3##ColorConfig##ConfigWindow", "Reset to default value")) {
				var colorDefaultObj = fieldInfo?.GetValue(ConfigurationManager.Default);
				if (colorDefaultObj != null && colorDefaultObj.GetType() == typeof(Vector4)) {
					color = (Vector4)colorDefaultObj;
				}
			}

			if(originalColor != color) {
				fieldInfo?.SetValue(ConfigurationManager.Config, color);
				onChanged?.Invoke(color);
				return true;
			}

			return false;
		}
		public static bool ConfigFloatFromTo(string propertyName, string label, out bool filterActiveAfter)
			=>	ConfigFloatFromTo(propertyName, label, "", out filterActiveAfter);
		public static bool ConfigFloatFromTo(string propertyName, string label)
			=>	ConfigFloatFromTo(propertyName, label, "", out _);
		public static bool ConfigFloatFromTo(string propertyName, string label, string description, out bool filterActiveAfter)
			=> ConfigVector2(propertyName, label, description, out filterActiveAfter, null, null, null, null, true, true);
		public static bool ConfigVector2(string propertyName, string label, Action<Vector2>? onChanged = null, float? speed = null, float? min = null, float? max = null, string? format = null)
			=> ConfigVector2(propertyName, label, "", out _, speed, min, max, format, false, false, onChanged);
		public static bool ConfigVector2(string propertyName, string label, string description, out bool filterActiveAfter, float? speed = null, float? min = null, float? max = null, string? format = null, bool displayChangeHighlight = false,bool asRange = false, Action<Vector2>? onChanged = null) {
			filterActiveAfter = false;

			// get current value
			var fieldInfo = typeof(Configuration).GetField(propertyName);
			if (fieldInfo == null) return false;
			var valueGet = fieldInfo?.GetValue(ConfigurationManager.Config);
			if (valueGet == null || valueGet.GetType() != typeof(Vector2)) return false;
			var value = (Vector2)valueGet;

			// get default value
			var valueDefaultObj = fieldInfo?.GetValue(ConfigurationManager.Default);
			if (valueDefaultObj == null || valueDefaultObj.GetType() != typeof(Vector2)) return false;
			var valueDefault = (Vector2)valueDefaultObj;

			var numberInputFrameWidth = ImGui.GetFontSize() * 2;

			speed  ??= 1;
			min    ??= asRange ? valueDefault.X : 0;
			max    ??= asRange ? valueDefault.Y : 0;
			format ??= "%.0f";

			// From
			// ----
			var isActiveFilter_X = asRange ? value.X > valueDefault.X : value.X != valueDefault.X;
			filterActiveAfter |= isActiveFilter_X;
			if (displayChangeHighlight && isActiveFilter_X) {
				ImGui.PushStyleColor(ImGuiCol.FrameBg, Styler.FilterIndicatorFrameColor);
				ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, Styler.FilterIndicatorFrameHoveredColor);
				ImGui.PushStyleColor(ImGuiCol.FrameBgActive, Styler.FilterIndicatorFrameActiveColor);
			}

			ImGui.SetNextItemWidth(numberInputFrameWidth);
			var isChangedX = ImGui.DragFloat($"##X##{propertyName}##{label}", ref value.X, speed.Value, min.Value, max.Value, format, ImGuiSliderFlags.AlwaysClamp);
			if (displayChangeHighlight && isActiveFilter_X) ImGui.PopStyleColor(3);

			ImGui.SameLine();
			ImGui.TextUnformatted("-");
			ImGui.SameLine();

			// To
			// --
			var isActiveFilter_Y = asRange ? value.Y < valueDefault.Y : value.Y != valueDefault.Y;
			filterActiveAfter |= isActiveFilter_Y;
			if (displayChangeHighlight && isActiveFilter_Y) {
				ImGui.PushStyleColor(ImGuiCol.FrameBg, Styler.FilterIndicatorFrameColor);
				ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, Styler.FilterIndicatorFrameHoveredColor);
				ImGui.PushStyleColor(ImGuiCol.FrameBgActive, Styler.FilterIndicatorFrameActiveColor);
			}

			ImGui.SetNextItemWidth(numberInputFrameWidth);
			var isChangedY = ImGui.DragFloat($"##Y##{propertyName}##{label}", ref value.Y, speed.Value, min.Value, max.Value, format, ImGuiSliderFlags.AlwaysClamp);
			if (displayChangeHighlight && isActiveFilter_Y) ImGui.PopStyleColor(3);

			// Label
			// -----
			string visibleLabel = label.LabelVisibleText();

			ImGui.SameLine();
			if (!description.IsNullOrWhitespace()) {
				GuiHelpers.TextTooltip(visibleLabel, description);
			} else {
				ImGui.Text(visibleLabel);
			}

			// Update value
			// ------------
			if (isChangedX || isChangedY) {
				fieldInfo?.SetValue(ConfigurationManager.Config, value);
				onChanged?.Invoke(value);
				return true;
			}
			return false;
		}
		public static bool ConfigFloat(string propertyName, string label, float? speed = null, float? min = null, float? max = null, string? format = null, Action<float>? onChanged = null)
			=> ConfigFloat<float>(propertyName, label, "", out _, speed, min, max, format, false, onChanged);
		public static bool ConfigFloat<T>(string propertyName, string label, Action<T>? onChanged = null, float? speed = null, float? min = null, float? max = null, string? format = null, bool displayIncDecButtons = false)
			=> ConfigFloat<T>(propertyName, label, "", out _, speed, min, max, format, false, onChanged, displayIncDecButtons);
		public static bool ConfigFloat(string propertyName, string label, Action<float>? onChanged = null, float? speed = null, float? min = null, float? max = null, string? format = null)
			=> ConfigFloat<float>(propertyName, label, "", out _, speed, min, max, format, false, onChanged);
		public static bool ConfigFloat<T>(string propertyName, string label, string description, out bool filterActiveAfter, float? speed = null, float? min = null, float? max = null, string? format = null, bool displayChangeHighlight = false, Action<T>? onChanged = null, bool displayIncDecButtons = false) {
			filterActiveAfter = false;

			// get current value
			var fieldInfo = typeof(Configuration).GetField(propertyName);
			if (fieldInfo == null) return false;
			var valueGet = fieldInfo?.GetValue(ConfigurationManager.Config);
			if (valueGet == null || valueGet.GetType() != typeof(T)) return false;
			var value = (float)Convert.ChangeType(valueGet, typeof(float));


			// get default value
			var valueDefaultObj = fieldInfo?.GetValue(ConfigurationManager.Default);
			if (valueDefaultObj == null || valueDefaultObj.GetType() != typeof(T)) return false;
			var valueDefault = (float)Convert.ChangeType(valueDefaultObj, typeof(float));

			var numberInputFrameWidth = ImGui.GetFontSize() * 4;

			speed  ??= 1f;
			min    ??= 0f;
			max    ??= 0f;
			format ??= "%.2f";

			// From
			// ----
			var isActiveFilter = value != valueDefault;
			filterActiveAfter |= isActiveFilter;
			if (displayChangeHighlight && isActiveFilter) {
				ImGui.PushStyleColor(ImGuiCol.FrameBg, Styler.FilterIndicatorFrameColor);
				ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, Styler.FilterIndicatorFrameHoveredColor);
				ImGui.PushStyleColor(ImGuiCol.FrameBgActive, Styler.FilterIndicatorFrameActiveColor);
			}

			ImGui.SetNextItemWidth(numberInputFrameWidth);
			var isChanged = ImGui.DragFloat($"##Float##Input##{propertyName}##{label}", ref value, speed.Value, min.Value, max.Value, format, ImGuiSliderFlags.AlwaysClamp);
			if (displayChangeHighlight && isActiveFilter) ImGui.PopStyleColor(3);

			ImGui.SameLine();
			if (displayIncDecButtons) {
				if (GuiHelpers.IconButton(FontAwesomeIcon.ChevronLeft)) {
					value -= speed.Value;
					isChanged = true;
				}
				ImGui.SameLine();
				if (GuiHelpers.IconButton(FontAwesomeIcon.ChevronRight)) {
					value += speed.Value;
					isChanged = true;}
				ImGui.SameLine();
			}

			// Label
			// -----
			string visibleLabel = label.LabelVisibleText();

			ImGui.SameLine();
			if (!description.IsNullOrWhitespace()) {
				GuiHelpers.TextTooltip(visibleLabel, description);
			} else {
				ImGui.Text(visibleLabel);
			}

			// reset to default
			// ----------------
			ImGui.SameLine();
			if (GuiHelpers.IconButtonNoBg(FontAwesomeIcon.Undo, $"##Undo##Input##{propertyName}##{label}", "Reset to default value")) {
				value = valueDefault;
				isChanged = true;
			}

			// Update value
			// ------------
			if (isChanged) {
				var minClamp = min.Value == 0f ? float.MinValue : min.Value;
				var maxClamp = max.Value == 0f ? float.MaxValue : max.Value;
				value = Math.Clamp(value, minClamp, maxClamp);

				var convertedValue = (T)Convert.ChangeType(value, typeof(T));
				fieldInfo?.SetValue(ConfigurationManager.Config, convertedValue);
				onChanged?.Invoke(convertedValue);
				return true;
			}
			return false;
		}
	}
}
