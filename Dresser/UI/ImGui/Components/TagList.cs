using System.Collections.Generic;
using System.Numerics;

using Dalamud.Bindings.ImGui;
using Dalamud.Utility;

using Dresser.Extensions;
using Dresser.Interfaces;
using Dresser.Models;

namespace Dresser.Gui.Components {
	public class TagList {

		public static void DrawTags(ITaggable inventoryItem) {
			DrawTags(inventoryItem, true, false, out var _, "iconItem");
		}
		public static bool DrawTags(ITaggable inventoryItem, bool leadLineBreak, bool interactive, out Tag? clickedTag, string extraLabel) {
			var tags = inventoryItem.Tags();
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

    }
}