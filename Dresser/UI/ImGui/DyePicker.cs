using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

using Dresser.Extensions;
using Dresser.Enums;
using Dresser.Interfaces;
using Dresser.Logic;
using Dresser.Services;
using Dresser.Models;
using Dresser.Models.DyeHistory;
using Dresser.Gui.Components;

using Dalamud.Bindings.ImGui;

using Lumina.Excel.Sheets;

namespace Dresser.Gui;

public class DyePicker<T> where T : IColor {
	const float _multiplicatorDyeSpacing = 0.00001f;

	public DyePicker() {
		Columns = T.PickerColumns();
	}



	public void Draw() {
		DrawLogic();
	}



	// Constants
	private const ImGuiKey KeyBindBrowseUp = ImGuiKey.UpArrow;
	private const ImGuiKey KeyBindBrowseDown = ImGuiKey.DownArrow;
	private const ImGuiKey KeyBindBrowseLeft = ImGuiKey.LeftArrow;
	private const ImGuiKey KeyBindBrowseRight = ImGuiKey.RightArrow;
	private const ImGuiKey KeyBindBrowseUpFast = ImGuiKey.PageUp;
	private const ImGuiKey KeyBindBrowseDownFast = ImGuiKey.PageDown;
	private const int FastScrollLineJump = 8; // number of lines on the screen?

	// Properties
	private bool SearchBarValidated = false;
	private int? LastSelectedItemKey = null;
	private readonly int Columns;
	private int IndexKey = 0;
	private Dictionary<ColorSlot, T?> CurrentDyesInEditor = new();
	private Dictionary<ColorSlot,byte?> CurrentDyeList = new();
	private IColorable? CurrentItem = null;
	private string SearchBarLabel = $"##dye_search";
	private string SearchBarHint = "Search...";
	private string DyeNameSearch => GearBrowser.SearchText();

	private int RowFromKey(int key) => (int)Math.Floor((double)(key / Columns));
	private int ColFromKey(int key) => key % Columns;
	private IEnumerable<T> Dyes => IColor.Gets<T>(DyeIndex);
	private T? Dye(byte stain) => Dyes.FirstOrDefault(i => i.Value() == stain);

	public void SetSelection(IColorable? colorable, bool resetSelected = true, bool applyPreviousDyesToNewItem = false) {
		if(colorable == null)
			return;

		if (applyPreviousDyesToNewItem && ConfigurationManager.Config.DyePickerKeepApplyOnNewItem) {
			foreach ((var dyeIndex, var currentDye) in CurrentDyeList) {
				if (currentDye == null) continue;

				switch (dyeIndex) {
					case ColorSlot.Slot0: colorable.Color0Id(currentDye.Value); break;
					case ColorSlot.Slot1: colorable.Color1Id(currentDye.Value); break;
				}
			}
		}

		if (colorable.IsColorableSlot0()) SetSelection(colorable.Color0Id(), ColorSlot.Slot0, resetSelected);
		if (colorable.IsColorableSlot1()) SetSelection(colorable.Color1Id(), ColorSlot.Slot1, resetSelected);


		SetCurrentColorable(colorable);
	}
	public void SetSelection(byte stain, ColorSlot index, bool resetSelected = true) {
		CurrentDyeList[index] = stain;
		CurrentDyesInEditor[index] = Dye(stain);
		if (resetSelected) LastSelectedItemKey = null;
	}
	public void SetSelection(T stain, ColorSlot index, bool resetSelected = true) {
		CurrentDyeList[index] = stain.Value();
		CurrentDyesInEditor[index] = stain;
		if(resetSelected) LastSelectedItemKey = null;
	}


	private Vector2 _headerPaddingIconSizeMult = new Vector2(0.20f, 0.20f);
	private void DrawLogic() {


		ImGui.BeginChild("##ItemDyeInformation##DyePicker##Dresser",new Vector2(ImGui.GetContentRegionAvail().X, ItemIcon.IconSize.Y + (ItemIcon.IconSize.Y *_headerPaddingIconSizeMult.Y *2)), false, ImGuiWindowFlags.NoScrollbar);



		try {
			DrawDyePickerHeader();
		} catch(Exception e) {
			PluginLog.Error(e, "Error while drawing dye picker header line 2");
		}finally {
			ImGui.EndChild();
		}


		ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, StainPickerItemSpacing);
		var size = Vector2.Clamp(CalculateStainAvailableSize(), Vector2.Zero, ImGui.GetContentRegionAvail());
		ImGui.BeginChild("##AvailableDyes##DyePicker##Dresser",size, false, ImGuiWindowFlags.HorizontalScrollbar);
		try {
			DrawStainAvailable();
		} catch (Exception ex) {
			PluginLog.Warning(ex, "Error in Dye Picker color square rendering.");
		} finally {
			ImGui.EndChild();
			ImGui.PopStyleVar(1);
		}

		ImGui.SameLine();

		ImGui.BeginChild("##DyeCommands##DyePicker##Dresser", new Vector2(ImGui.GetContentRegionAvail().X,size.Y));
		try {
			DrawSideBar();
		} catch (Exception ex) {
			PluginLog.Warning(ex, "Error rendering of dye picker side bar.");
		} finally {
			ImGui.EndChild();
		}


	}

	private void DrawStainAvailable() {

		IEnumerable<T> dyesFiltered = Dyes;

			IndexKey = 0;
			bool isOneSelected = false; // allows one selection per foreach

			foreach (var i in dyesFiltered) {
				bool selecting = false;
				bool isCurrentActive = IndexKey == LastSelectedItemKey;
				bool isMatchingSearch = DyeNameSearch.Length == 0 || (i.Name().Contains(DyeNameSearch, StringComparison.OrdinalIgnoreCase) || i.NameAlt().Contains(DyeNameSearch, StringComparison.OrdinalIgnoreCase));

				var drawnLineTurpe = DrawDyePickerItem(i, isCurrentActive, !isMatchingSearch);
				selecting |= drawnLineTurpe.Item1;

				if (!isOneSelected) {
					selecting |= ImGui.IsKeyPressed(KeyBindBrowseUp) && RowFromKey(IndexKey) == RowFromKey(LastSelectedItemKey ?? 0) - 1 && ColFromKey(IndexKey) == ColFromKey(LastSelectedItemKey ?? 0);
					selecting |= ImGui.IsKeyPressed(KeyBindBrowseDown) && RowFromKey(IndexKey) == RowFromKey(LastSelectedItemKey ?? 0) + 1 && ColFromKey(IndexKey) == ColFromKey(LastSelectedItemKey ?? 0);
					selecting |= ImGui.IsKeyPressed(KeyBindBrowseUpFast) && RowFromKey(IndexKey) == RowFromKey(LastSelectedItemKey ?? 0) - FastScrollLineJump && ColFromKey(IndexKey) == ColFromKey(LastSelectedItemKey ?? 0);
					selecting |= ImGui.IsKeyPressed(KeyBindBrowseDownFast) && RowFromKey(IndexKey) == RowFromKey(LastSelectedItemKey ?? 0) + FastScrollLineJump && ColFromKey(IndexKey) == ColFromKey(LastSelectedItemKey ?? 0);
					selecting |= ImGui.IsKeyPressed(KeyBindBrowseLeft) && ColFromKey(IndexKey) == ColFromKey(LastSelectedItemKey ?? 0) - 1 && RowFromKey(IndexKey) == RowFromKey(LastSelectedItemKey ?? 0);
					selecting |= ImGui.IsKeyPressed(KeyBindBrowseRight) && ColFromKey(IndexKey) == ColFromKey(LastSelectedItemKey ?? 0) + 1 && RowFromKey(IndexKey) == RowFromKey(LastSelectedItemKey ?? 0);
					selecting |= SearchBarValidated;
				}

				if (selecting) {
					if (ImGui.IsKeyPressed(KeyBindBrowseUp) || ImGui.IsKeyPressed(KeyBindBrowseDown) || ImGui.IsKeyPressed(KeyBindBrowseUpFast) || ImGui.IsKeyPressed(KeyBindBrowseDownFast))
						ImGui.SetScrollY(ImGui.GetCursorPosY() - (ImGui.GetWindowHeight() / 2));

					if (GearBrowser.SelectedSlot.HasValue) {

						PluginServices.ApplyGearChange.ApplyDye(ConfigurationManager.Config.SelectedCurrentPlate, GearBrowser.SelectedSlot.Value, i.Value(), DyeIndex);
					}

					// assigning cache vars
					LastSelectedItemKey = IndexKey;
					isOneSelected = true;
					CurrentDyeList[DyeIndex] = i.Value();
					CurrentDyesInEditor[DyeIndex] = i;
				}
				IndexKey++;
			}



	}

	private int DyeLastSubOrder = -1;
	private float NewShadeMarginY => ConfigurationManager.Config.DyePickerDyeSize.Y * 0.33f;
	private Vector2 StainPickerItemSpacing => ConfigurationManager.Config.DyePickerDyeSize * _multiplicatorDyeSpacing;
	private (bool, bool) DrawDyePickerItem(T i, bool isActive, bool faded) {
		bool isThisRealNewLine = IndexKey % Columns == 0;
		bool isThisANewShade = i.SubOrder() == 1;

		if (!isThisRealNewLine && isThisANewShade) {
			// skip some index key if we don't finish the row
			int howManyMissedButtons = Columns - (DyeLastSubOrder % Columns);
			IndexKey += howManyMissedButtons;
		} else if (!isThisRealNewLine && !isThisANewShade)
			ImGui.SameLine();
		if (isThisANewShade)
			ImGui.SetCursorPosY(ImGui.GetCursorPosY() + NewShadeMarginY) ;

		DyeLastSubOrder = i.SubOrder();

		// as we previously changed the index key, let's calculate calculate isActive again
		if (LastSelectedItemKey == null && CurrentDyeList.TryGetValue(DyeIndex, out var stain) && stain != null) isActive = i.Value() == stain.Value;
		else isActive = IndexKey == LastSelectedItemKey;

		var selecting = DrawStainIcon(i, isActive, faded, out var interactions);
		selecting |= !CurrentDyeList.ContainsValue(i.Value())

					&& interactions.IsHovered
					&& (ImGui.GetIO().KeyCtrl
						|| ImGui.GetIO().MouseDown[(int)ImGuiMouseButton.Left] // this is already handled by DrawStainIcon()
						);

		return (selecting, ImGui.IsItemFocused());
	}
	private Vector2 CalculateStainAvailableSize() {
		var width = 0f;
		var height = 0f;

		var indexKey = 0;
		var dyeLastSubOrder = -1;

		int numberOfRows = 0;
		int numberOfShades = 0;
		foreach (var i in Dyes)
		{
			bool isThisRealNewLine = indexKey % Columns == 0;
			bool isThisANewShade = i.SubOrder() == 1;

			if (!isThisRealNewLine && isThisANewShade) {
				// skip some index key if we don't finish the row
				int howManyMissedButtons = Columns - (dyeLastSubOrder % Columns);
				indexKey += howManyMissedButtons;
				// new shade when it's not a proper newline
				// numberOfRows++;
			}

			if (isThisANewShade) {
				// new shade, add a Y margin and a row
				numberOfShades++;
				numberOfRows++;
			} else if (isThisRealNewLine) {
				numberOfRows++;
			}

			dyeLastSubOrder = i.SubOrder();

			indexKey++;
		}
		width += (Columns * ConfigurationManager.Config.DyePickerDyeSize.X); // size of the stain picker
		width += (Columns-1) * StainPickerItemSpacing.X; // space in between
		width += 2 * ImGui.GetStyle().FramePadding.X; // paddings
		width += ImGui.GetStyle().ScrollbarSize; // scrollbar if needed

		height += ConfigurationManager.Config.DyePickerDyeSize.Y * numberOfRows;
		height += StainPickerItemSpacing.Y * (numberOfRows-1);
		height += NewShadeMarginY * numberOfShades;
		height += 2 * ImGui.GetStyle().FramePadding.Y; // paddings
		height += ImGui.GetStyle().ScrollbarSize; // scrollbar if needed

		return new (width, height);
	}
	private bool DrawStainIcon(IColor i, bool isActive, bool faded, out ElementUserInputs interactions, string extraLabel = "") {

		interactions = new ElementUserInputs();

		var bordSize = ConfigurationManager.Config.DyePickerDyeSize * 1.28f;
		var overflowSize = (bordSize - ConfigurationManager.Config.DyePickerDyeSize) / 2;

		var startPos = ImGui.GetCursorScreenPos() - overflowSize;
		var endPos = startPos + bordSize;

		var draw = ImGui.GetWindowDrawList();

		var size = ConfigurationManager.Config.DyePickerDyeSize;
		var hiddenLabel = extraLabel + $"##{i.Name()}##{i.Value()}##InvisibleButton";
		var colorStainTexWrap = PluginServices.ImageGuiCrop.GetPart(UldBundle.ColorChooser_StainColor);
		if (colorStainTexWrap == null) return false;
		var pos = ImGui.GetCursorScreenPos();
		var wasHovered = GuiHelpers.IsHovered(hiddenLabel);

		var colorStain = i.ColorVector4() ?? Vector4.Zero;
		var colorStainNotStained = Vector4.Zero.WithAlpha(1f);
		var colorBorder = Vector4.One.Darken(0.3f);
		var colorMetal = colorStain.Saturate(0.5f).Lighten(0.7f).WithAlpha(0.78f);
		var colorSearchMatch = Vector4.One.WithAlpha(0.4f);

		if (faded) {
			colorStain = colorStain.WithAlpha(0.25f);
			colorStainNotStained = colorStainNotStained.WithAlpha(0.25f);
			colorMetal = colorMetal.WithAlpha(0.15f);
		}

		// draw the color
		draw.AddImage(colorStainTexWrap.Handle, startPos, endPos, Vector2.Zero, Vector2.One, ImGui.ColorConvertFloat4ToU32(colorStain));

		// draw the "n/a" crossed for no dye
		if (i.Value() == T.NoColorValue()) {
			var colorStainNotStainedTexWrap = PluginServices.ImageGuiCrop.GetPart(UldBundle.ColorChooser_StainNotStained);
			if (colorStainNotStainedTexWrap != null) draw.AddImage(colorStainNotStainedTexWrap.Handle, startPos, endPos, Vector2.Zero, Vector2.One, ImGui.ColorConvertFloat4ToU32(colorStainNotStained));
		}
		interactions.IsHovered = ImGui.IsMouseHoveringRect(pos, pos + size);
		interactions.IsClickedLeft = ImGui.InvisibleButton(hiddenLabel,size);

		GuiHelpers.Hovering(hiddenLabel, interactions.IsHovered);

		GuiHelpers.Tooltip(() => {
			ImGui.Text($"{i.Name()}");
		});

		// if dye is metallic, put some gloss
		if (i.IsMetallic()) {
			var stainMetalTex = PluginServices.ImageGuiCrop.GetPart(UldBundle.ColorChooser_StainMetallic);
			if (stainMetalTex != null) draw.AddImage(
				stainMetalTex.Handle,
				startPos,
				endPos,
				Vector2.One,
				Vector2.Zero,
				ImGui.ColorConvertFloat4ToU32(colorMetal));
		}
		// put a border
		var stainBorderTex = PluginServices.ImageGuiCrop.GetPart(UldBundle.ColorChooser_StainOutline);
		if (stainBorderTex != null) draw.AddImage(
			stainBorderTex.Handle,
			startPos,
			endPos,
			Vector2.Zero,
			Vector2.One,
			ImGui.ColorConvertFloat4ToU32(colorBorder));

		// if is active, put the outline effect
		if (isActive || wasHovered || GearBrowser.SearchText().Length > 0) {

			var stainHoverTex = PluginServices.ImageGuiCrop.GetPart(UldBundle.ColorChooser_StainHover);
			if (isActive || wasHovered) {
				if (stainHoverTex != null) draw.AddImage(
					stainHoverTex.Handle,
					startPos,
					endPos);
			}

			// highlight not faded when searching
			if (GearBrowser.SearchText().Length > 0 && !faded) {
				if (stainHoverTex != null) draw.AddImage(
					stainHoverTex.Handle,
					startPos,
					endPos,
					Vector2.Zero,
					Vector2.One,
					ImGui.ColorConvertFloat4ToU32(colorSearchMatch));
			}
		}

		return interactions.IsClickedLeft;
	}

	private void SetCurrentColorable(IColorable colorable) {
		CurrentItem = colorable;
		// var maxIndex = colorable
		// set index to max color slot of the item if the index is higher than possible slot for the item
		if (colorable.MaxColorSlot().IsLowerThan(DyeIndex))
			DyeIndex = colorable.MaxColorSlot();

		// set index to first color slot if the index is at none
		if (colorable.MaxColorSlot().IsHigherThan(ColorSlot.None) && DyeIndex == ColorSlot.None)
			DyeIndex = ColorSlot.Slot0;
	}
	private void SetCurrentColorSlot(ColorSlot colorSlot) => DyeIndex = colorSlot;
	private ColorSlot DyeIndex = ColorSlot.Slot0;
	public void CircleIndex(ColorSlot? index = null){
		if (index.HasValue) {
			DyeIndex = index.Value;
			return;
		}

		var newIndex = DyeIndex++;
		var maxDyeIndex = Enum.GetValues<ColorSlot>().Max();
		if (newIndex > maxDyeIndex) newIndex = ColorSlot.Slot0;
		DyeIndex = newIndex;
	}


	private void DrawDyePickerHeader()
	{

		var buttonsHeight = ItemIcon.IconSize.Y * 0.75f;
		ImGui.SetCursorPos(ImGui.GetCursorPos() + (ItemIcon.IconSize *_headerPaddingIconSizeMult));

		if (CurrentItem is IIconable iconable) {
			iconable?.DrawIcon();
		}


		ImGui.SameLine();
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (ItemIcon.IconSize.X *_headerPaddingIconSizeMult.X));
		ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ((ItemIcon.IconSize.X - buttonsHeight) / 2));

		var dyeCount = CurrentItem?.ColorCount() ?? 1;
		// var numberOfIconButtons = 2; // swapDye and keepDying

		// var iwd = ConfigurationManager.Config.DyePickerDyeSize.X;
		//var iis = ImGui.GetStyle().ItemInnerSpacing.X; // child frame border ? idk
		var isp = ImGui.GetStyle().ItemSpacing.X; // space between 2 items, usually from a SameLine
		//var fpd = ImGui.GetStyle().FramePadding.X; // spacing inside a child frame, appears on both sides
		//var wpd = ImGui.GetStyle().WindowPadding.X; // window
		// var mrg = ImGui.GetFontSize() * 0.5f; // some extra margin because it only shrinks below the window size, not equal

		var posFirstButton = ImGui.GetCursorPos();
		var posFirstButtonScreen = ImGui.GetCursorScreenPos();
		var widthSelectorAllButtons = ImGui.GetContentRegionAvail().X
			// - (isp * (dyeCount -1)) // here we don't have -1 because we always put a SameLine() after the dye selectors
			- (ItemIcon.IconSize.X *_headerPaddingIconSizeMult.X) // right margin
			;

		var widthOfOneDyeSelectorButton =
				(widthSelectorAllButtons / dyeCount) // just divide  the left side by number of dyes
				- (isp * (dyeCount - 1)) // we exclude margins as they will be added outside
			;

		var buttonSize4 = new Vector2(widthOfOneDyeSelectorButton, buttonsHeight);

		// calculate stuff for inside the button
		var stainIconSize = ConfigurationManager.Config.DyePickerDyeSize;
		var paddingDyeButton = (buttonSize4 - stainIconSize) / 2;

		// ConfigurationManager.Config.DyePickerDye1Or2SelectedBg
		var extraMargin = ItemIcon.IconSize * 0.08f;
		ImGui.GetWindowDrawList().AddRect(posFirstButtonScreen-extraMargin, posFirstButtonScreen + new Vector2(widthSelectorAllButtons,buttonSize4.Y) + (extraMargin),ImGui.ColorConvertFloat4ToU32(ConfigurationManager.Config.DyePickerDye1Or2SelectedBg), Styler.BigButtonRounding * 1.5f,0, Styler.BigButtonBorderThickness);

		var dyeIndexList = Enum.GetValues<ColorSlot>().Where(cs=>(byte)cs < dyeCount);
		foreach (var dyeIndex in dyeIndexList) {
			var dyeIndexPlus1 = (byte)dyeIndex + 1;
			ImGui.SetCursorPos(posFirstButton
								+ (((byte)dyeIndex) // multiply by dye index
									* new Vector2(
										buttonSize4.X // the button size (only on second button to move it on the right
										+ (isp * 2) // some padding
										,0)));
			// adjust height to icon
			// ImGui.SetCursorPos(new Vector2(ImGui.GetCursorPosX(), ImGui.GetCursorPosY() + ItemIcon.IconSize.Y * 0.15f));

			var posBackup = ImGui.GetCursorScreenPos();
			var posBackup3 = ImGui.GetCursorPos();


			if (!CurrentDyesInEditor.TryGetValue(dyeIndex, out var i)) i = default;

			var isActive = dyeIndex == DyeIndex;
			// Vector4? textCo = dyeIndex == DyeIndex ? ConfigurationManager.Config.DyePickerDye1Or2SelectedColor : null;
			// Vector4  BgCo   = dyeIndex == DyeIndex ? ConfigurationManager.Config.DyePickerDye1Or2SelectedBg : ImGui.GetStyle().Colors[(int)ImGuiCol.ChildBg];

			// var childFrameCol = ImRaii.PushColor(ImGuiCol.FrameBg, BgCo);



			// if (ImGui.BeginChildFrame(115919u + dyeIndex, new Vector2(widthOfOneDyeSelectorButton, ConfigurationManager.Config.DyePickerDyeSize.Y + (ImGui.GetStyle().FramePadding.Y*2)))){
			//

			var colorLabel = $"{i?.Name() ?? "No Color"}##{i?.Value() ?? 0}##stain{dyeIndex}##selected1";
			var colorVec4 = i?.ColorVector4() ?? new Vector4(0, 0, 0, 0);
			var clicked = GuiHelpers.ButtonDrawList(colorLabel, buttonSize4, ConfigurationManager.Config.BrowserVerticalTabButtonsBg, ConfigurationManager.Config.DyePickerDye1Or2SelectedBg, Styler.BigButtonRounding, isActive);
			var posBackup2 = ImGui.GetCursorPos();

			ImGui.SameLine();
			ImGui.SetCursorPos(posBackup3);


			// ImGui.SetCursorScreenPos(posBackup);


			var posDyeIdent1 = ImGui.GetCursorScreenPos() + new Vector2(0, paddingDyeButton.Y);
			DrawIndexIndicator(dyeIndex, posDyeIdent1, isActive);
			// var colorFlags = ImGuiColorEditFlags.NoDragDrop;
			// if (i == null) colorFlags |= ImGuiColorEditFlags.NoPicker | ImGuiColorEditFlags.AlphaPreview;
			// clicked |= ImGui.ColorButton(colorLabel, colorVec4, colorFlags, ConfigurationManager.Config.DyePickerDyeSize);

			// ImGui.SameLine();
			// clicked |= GuiHelpers.ButtonNoBg((hl, v) => ImGui.Button(colorLabel + "##textbutton" + hl), $"##zzzzzz{DyeIndex}##{i?.RowId}","",textCo);

			// ImGui.SetCursorScreenPos(posBackup + ImGui.GetStyle().FramePadding * 2 + new Vector2(ImGui.GetStyle().ItemSpacing.X, 0) + new Vector2(ConfigurationManager.Config.DyePickerDyeSize.X,paddingDyeButton.Y));
			ImGui.SetCursorScreenPos(posDyeIdent1 + new Vector2(
				ConfigurationManager.Config.DyePickerDyeSize.X // the widget above
				+ (ConfigurationManager.Config.DyePickerDyeSize.X * 0.5f) // some margin
				,0));

			if (i != null) {
				DrawStainIcon(i, false, false,out var interactions, $"##from##{dyeIndex}##StainButtonHeader");
			}

			if (clicked) {
				DyeIndex = dyeIndex;
				LastSelectedItemKey = null;
			}

			ImGui.SetCursorPos(posBackup2);
			// 	ImGui.EndChildFrame();
			// }
			// childFrameCol.Dispose();
			ImGui.SameLine();
		}



	}

	private void DrawIndexIndicator(ColorSlot index, Vector2 pos, bool isActive, float multSize = 1f) {
			var iconUld = isActive ? UldBundle.ColorantToggleButton_DyeIndicatorActive : UldBundle.ColorantToggleButton_DyeIndicatorInactive;
			var stainBorderTex = PluginServices.ImageGuiCrop.GetPart(iconUld);
			if (stainBorderTex != null) ImGui.GetWindowDrawList().AddImage(
				stainBorderTex.Handle,
				pos,
				pos + (ConfigurationManager.Config.DyePickerDyeSize * multSize),
				Vector2.Zero,
				Vector2.One,
				ImGui.ColorConvertFloat4ToU32(Vector4.One));
			var fontHandle = GuiHelpers.FontHandle(GuiHelpers.Font.Title, multSize != 1f ? (ImGui.GetFontSize() * 1.75f) * multSize : null);
			fontHandle.Push();
			ImGui.GetWindowDrawList().AddText(pos + ((ConfigurationManager.Config.DyePickerDyeSize.X * multSize) * new Vector2( 0.75f, 0.25f)),ImGui.ColorConvertFloat4ToU32(Vector4.One.WithAlpha(0.8f)),$"{index.ToString()}");
			fontHandle.Pop();

	}
	private void DrawSideBar() {

		var dyeCount = CurrentItem?.ColorCount() ?? 1;
		// var spacing = ImGui.GetContentRegionAvail().X - widthOfRightSide;
		// ImGui.SetCursorPosX(ImGui.GetCursorPosX() + spacing);

		if (dyeCount != 2) ImGui.BeginDisabled();
		if (GuiHelpers.GameButton(UldBundle.ColorantButton_Swap, "##SwapDyes##DyePicker", "", ConfigurationManager.Config.DyePickerDyeSize * 1.5f)) {
			SwapDyesOneItem();
		}
		if (dyeCount != 2) ImGui.EndDisabled();
		GuiHelpers.Tooltip("Swap dyes between dye 1 and dye 2");

		ImGui.SameLine();

		if (GuiHelpers.GameButton(UldBundle.ColorantButton_Swap, "##SwapDyesAll##DyePicker", "Swap dyes between dye 1 and dye 2 for all items in the plate", ConfigurationManager.Config.DyePickerDyeSize * 1.5f, new(1,0.7f,0.9f,1))) {
			SwapDyesAllItem();
		}

		// ImGui.SameLine();
		GuiHelpers.IconToggleButtonNoBg(FontAwesomeIcon.PaintRoller, ref ConfigurationManager.Config.DyePickerKeepApplyOnNewItem, "##KeepDyingOnNewItem##DyePicker", "Keep dyeing when a new item is selected in the browser", ConfigurationManager.Config.DyePickerDyeSize);
		ImGui.SameLine();
		if (GuiHelpers.IconButtonNoBg(FontAwesomeIcon.SprayCan, "##DyeAllWithCurrentSelectedSlot##DyePicker", "Dye all items in the plate with this item's dyes", ConfigurationManager.Config.DyePickerDyeSize)) {
			PluginServices.ApplyGearChange.DyeAllWithCurrentSelectedSlot();
		}
		ImGui.SameLine();
		if (GuiHelpers.IconButtonNoBg(FontAwesomeIcon.Eraser, "##DyeWithNoDye##DyePicker", "Remove all dyes from this item", ConfigurationManager.Config.DyePickerDyeSize)) {
			PluginServices.ApplyGearChange.DyeWithNone();
		}
		ImGui.SameLine();
		if (GuiHelpers.IconButtonNoBg(FontAwesomeIcon.Dumpster, "##DyeAllWithNoDye##DyePicker", "Remove dyes from all items in the plate", ConfigurationManager.Config.DyePickerDyeSize)) {
			PluginServices.ApplyGearChange.DyeAllWithNone();
		}



		if (GuiHelpers.GameButton(UldBundle.ColorantButton_Undo, "##Undo##DyePicker", "", ConfigurationManager.Config.DyePickerDyeSize * 1.5f)) {
			PluginServices.ApplyGearChange.DyeHistoryUndo();
		}
		ImGui.SameLine();
		if (GuiHelpers.GameButton(UldBundle.ColorantButton_Redo, "##Redo##DyePicker", "", ConfigurationManager.Config.DyePickerDyeSize * 1.5f)) {
			PluginServices.ApplyGearChange.DyeHistoryRedo();
		}



		DrawDyeHistory();
	}
	private void DrawDyeHistory() {

		if (ImGui.CollapsingHeader("History##DyeHistory##DyePicker")) {
			ImGui.NewLine();

			var displayLines = 6;
			var currentDyeHistoryPlate = PluginServices.ApplyGearChange.GetCurrentPlateDyeHistory();

			int indexRangeStart;
			int indexRangeCount;

			if (currentDyeHistoryPlate.Entries.Count < (displayLines -1)) {
				indexRangeCount = int.Clamp(displayLines, 0 , currentDyeHistoryPlate.Entries.Count+1);
				indexRangeStart = int.Clamp(currentDyeHistoryPlate.Entries.Count - (displayLines - 1), -1 , currentDyeHistoryPlate.Entries.Count);
			}
			else {
				indexRangeCount = displayLines;

				// index in the middle
				var middleIndex = currentDyeHistoryPlate.Index - (displayLines / 2);
				indexRangeStart = int.Clamp(middleIndex, -1, currentDyeHistoryPlate.Entries.Count);

				// index near top or bottom
				indexRangeStart = int.Clamp(indexRangeStart, -1, (currentDyeHistoryPlate.Entries.Count - displayLines));
			}

			// if we start at -1, remove 1 from the count to get, as we insert the -1 entry just after
			if(indexRangeStart == -1 && indexRangeCount > 0) indexRangeCount--;

			var entries = currentDyeHistoryPlate.Entries.GetRange(int.Clamp(indexRangeStart, 0,int.MaxValue), indexRangeCount);

			// insert the -1 entry if required
			if (indexRangeStart == -1) {
				var entryZero = new Entry(SlotEx.Body, ColorSlot.Slot0, 0, 0);
				var zzz = entries.FirstOrDefault();
				if (zzz != null) {
					entryZero.Slot = zzz.Slot;
					entryZero.DyeIndex = zzz.DyeIndex;
					entryZero.DyeIdTo = zzz.DyeIdFrom;
				}
				entries.Insert(0, entryZero);
			}

			int ind = indexRangeStart;
			foreach (var dyeHistoryEntry in entries) {

				var currentDyeColor = ind == currentDyeHistoryPlate.Index ? new Vector4(1,0,0,1) : ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
				// ImGui.TextColored(currentDyeColor ,$"{dyeHistoryEntry.Slot} {dyeHistoryEntry.DyeIndex} ");


				var rowStartPos = ImGui.GetCursorScreenPos();

				ImGui.Text("");
				ImGui.SameLine();


				var numberPos = ImGui.GetCursorScreenPos();
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ConfigurationManager.Config.DyePickerDyeSize.X*0.2f);

				var tex = PluginServices.ImageGuiCrop.GetPartArmourySlot(dyeHistoryEntry.Slot);
				if (tex != null) {
					ImGui.GetWindowDrawList().AddImage(tex.Handle, ImGui.GetCursorScreenPos(), ImGui.GetCursorScreenPos() + (ConfigurationManager.Config.DyePickerDyeSize));
					ImGui.SameLine();
					ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ConfigurationManager.Config.DyePickerDyeSize.X);
				}

				ImGui.GetWindowDrawList().AddText(numberPos, ImGui.ColorConvertFloat4ToU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Text]),$"{ind + 1}.");

				DrawIndexIndicator(dyeHistoryEntry.DyeIndex, ImGui.GetCursorScreenPos(), false, 0.75f);
				ImGui.SameLine();
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (ConfigurationManager.Config.DyePickerDyeSize.X * 2));

				DrawStainIcon(dyeHistoryEntry.StainFrom<T>(), false, false, out var _1, $"##from##{ind}##DyeHistory##Sidebar##DyePicker");
				ImGui.SameLine();




				// put an arrow for "this dye changed into this one"
				var texInto = PluginServices.ImageGuiCrop.GetPart(UldBundle.ColorantToggleButton_IntoDye);
				ImGui.GetWindowDrawList().AddImage(texInto.Handle, ImGui.GetCursorScreenPos(), ImGui.GetCursorScreenPos() + ConfigurationManager.Config.DyePickerDyeSize, Vector2.Zero, Vector2.One, ImGui.ColorConvertFloat4ToU32(new Vector4(1f, 1f, 1f, 0.5f)));
				ImGui.SameLine();
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ConfigurationManager.Config.DyePickerDyeSize.X);

				var rowEndPos = ImGui.GetCursorScreenPos() + ConfigurationManager.Config.DyePickerDyeSize;
				DrawStainIcon(dyeHistoryEntry.StainTo<T>(),   false, false,out var _2, $"##to##{ind}##DyeHistory##Sidebar##DyePicker");
				// ImGui.SameLine();




				if (ind == currentDyeHistoryPlate.Index) {
					ImGui.GetWindowDrawList().AddRect(rowStartPos, rowEndPos,ImGui.ColorConvertFloat4ToU32(ConfigurationManager.Config.DyePickerDye1Or2SelectedBg),ItemIcon.IconSize.X * 0.05f,0,ItemIcon.IconSize.X * 0.02f);
				}

				ind++;

			}
		}
	}



	private void SwapDyesOneItem() {
		if (!PluginServices.ApplyGearChange.SwapDyesForCurrentSlotInCurrentPlate()) return;
		SwapDyesDyePicker();

	}
	private void SwapDyesAllItem() {
		PluginServices.ApplyGearChange.SwapDyesForAllItemsInCurrentPlate();
		SwapDyesDyePicker();
	}

	private void SwapDyesDyePicker() {
		CircleIndex();
		if (CurrentDyesInEditor.TryGetValue(ColorSlot.Slot0, out var s1) && CurrentDyesInEditor.TryGetValue(ColorSlot.Slot1, out var s2) && s1 != null && s2 != null) {
			CurrentDyesInEditor[ColorSlot.Slot0] = s2;
			CurrentDyesInEditor[ColorSlot.Slot1] = s1;
			CurrentDyeList[ColorSlot.Slot0] = s2.Value();
			CurrentDyeList[ColorSlot.Slot1] = s1.Value();
		}
	}
}
