using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using CriticalCommonLib.Extensions;
using CriticalCommonLib.Models;

using Dalamud.Game.Config;
using Dalamud.Interface;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Windowing;

using Dresser.Extensions;
using Dresser.Enums;
using Dresser.Interfaces;
using Dresser.Logic;
using Dresser.Services;
using Dresser.Models;
using Dresser.Gui.Components;

using Dalamud.Bindings.ImGui;

using Lumina.Excel.Sheets;

using InventoryItem = Dresser.Models.InventoryItem;

namespace Dresser.Gui;

public partial class CurrentGear : Window, IDisposable {
	private Plugin Plugin;
	public CurrentGear(Plugin plugin) : base(
		"Current Gear",
		ImGuiWindowFlags.AlwaysAutoResize
		| ImGuiWindowFlags.NoScrollbar
		| ImGuiWindowFlags.NoTitleBar
		) {
		this.SizeConstraints = new WindowSizeConstraints {
			MinimumSize = new Vector2(10),
			MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
		};
		this.Plugin = plugin;
	}

	public override void PreDraw()
		=> Styler.PushStyleCollection();
	public override void PostDraw()
		=> Styler.PopStyleCollection();
	public override void PreOpenCheck() {
		if (ConfigurationManager.Config.SelectCurrentGearsetOnOpenCurrentGearWindow) {
			var gearsetPlateNumber = GearSets.CurrentGearsetToPlateNumber();
			PluginLog.Error($"found gearset plate number {gearsetPlateNumber}");
			if (gearsetPlateNumber.HasValue) {
				ConfigurationManager.Config.SelectedCurrentPlate = gearsetPlateNumber.Value;
			}
		}
	}
	public override void OnOpen() {
		base.OnOpen();
		if (GearBrowser.SelectedSlot == null) PluginServices.ApplyGearChange.SelectCurrentSlot(ConfigurationManager.Config.CurrentGearSelectedSlot);
		PluginServices.ApplyGearChange.EnterBrowsingMode();
	}

	public override void OnClose() {
		base.OnClose();
		PluginServices.ApplyGearChange.ExitBrowsingMode();
		ConfigurationManager.SaveAsync();
	}
	public void Dispose() { }

	private static ushort? PlateSlotButtonHovering = null;
	public override void Draw() {

		TitleBar.Draw(this, "Plate Creation");

		DrawPlateSelector();
		ImGui.SameLine();
		DrawSlots();


		DrawChildren();
	}

	private static Vector2 SizeGameCircleIcons => Vector2.One * 65 * ConfigurationManager.Config.IconSizeMult;
	private static void DrawBottomButtons() {
		if (PluginServices.Context.LocalPlayer == null) return;

		ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
		ImGui.BeginGroup();
		try {
			int index = 0;

			//if (GuiHelpers.IconButtonTooltip(FontAwesomeIcon.ArrowCircleUp, "Apply plate appearance", default))
			//	PluginServices.ApplyGearChange.ApplyCurrentPendingPlateAppearance();
			//ImGui.SameLine();


			//if (GuiHelpers.GameButton(UldBundle.CircleLargeQuestionMark, "OpenHelp##CurrentGear", $"Show helps and tricks", SizeGameCircleIcons)) {
			//	Help.Open();
			//}
			//ImGui.SameLine();
			if (GuiHelpers.GameButtonCircleToggle(UldBundle.CircleSmallWeapon, ref ConfigurationManager.Config.CurrentGearDisplayWeapon, "Display Sheathed Arms##CurrentGear", "Display Sheathed Arms", SizeGameCircleIcons)) {
				PluginServices.Context.LocalPlayer.SetWeaponVisibility();
			}
			index++;
			if(index % ConfigurationManager.Config.BottomButtonsRowSize != 0)
				ImGui.SameLine();


			if (GuiHelpers.GameButtonCircleToggle(UldBundle.CircleSmallHat, ref ConfigurationManager.Config.CurrentGearDisplayHat, "Display Headgear##CurrentGear", "Display Headgear", SizeGameCircleIcons)) {
				PluginServices.Context.LocalPlayer.SetHatVisibility();
			}
			index++;
			if(index % ConfigurationManager.Config.BottomButtonsRowSize != 0)
				ImGui.SameLine();

			if (GuiHelpers.GameButtonCircleToggle(UldBundle.CircleSmallVisor, ref ConfigurationManager.Config.CurrentGearDisplayVisor, "Manually adjust visor##CurrentGear", "Manually adjust visor", SizeGameCircleIcons)) {
				PluginServices.Context.LocalPlayer.SetVisorVisibility();
			}
			index++;
			if(index % ConfigurationManager.Config.BottomButtonsRowSize != 0)
				ImGui.SameLine();

			if (GuiHelpers.GameButtonCircleToggle(UldBundle.CircleSmallDisplayGear, ref ConfigurationManager.Config.CurrentGearDisplayGear, "DisplayGear##CurrentGear", "Display Gear", SizeGameCircleIcons)) {
				PluginServices.ApplyGearChange.ToggleDisplayGear();
			}
			index++;
			if(index % ConfigurationManager.Config.BottomButtonsRowSize != 0)
				ImGui.SameLine();



			// new line (not sameline)
			var changePostureConfigState = PluginServices.Context.ChangePostureConfigState;
			if (GuiHelpers.GameIconButtonToggle(PluginServices.Storage.ChangePoseIconId, ref changePostureConfigState, "ChangePostureToggle##CurrentGear", "Click to Change posture\nHold shift + click to disable/enable auto change posture\n(Character Configuration > Control Settings > Character > Randomize idle animation)", SizeGameCircleIcons)) {
				if (ImGui.GetIO().KeyShift) {
					PluginServices.Context.ChangePostureConfigState = changePostureConfigState;
					PluginServices.Framework.RunOnFrameworkThread(() => {
						PluginServices.GameConfig.Set(UiConfigOption.IdleEmoteRandomType, PluginServices.Context.ChangePostureConfigState);
					});
				} else {
					PluginServices.Actions.ExecuteChangePosture();
				}
			}
			index++;
			if(index % ConfigurationManager.Config.BottomButtonsRowSize != 0)
				ImGui.SameLine();


			if (PluginServices.Context.IsAnyPlateSelectionOpen) {
				if (GuiHelpers.GameButton(UldBundle.CircleLargeRefresh2, "OverwritePendingWithCurrent##CurrentGear", $"Overwrite portable plate {ConfigurationManager.Config.SelectedCurrentPlate + 1} with the plate you are currently viewing in Glamour Dresser or Plate Selection skill", SizeGameCircleIcons)) {
					PluginServices.ApplyGearChange.OverwritePendingWithCurrentPlate();
				}
				index++;
				if(index % ConfigurationManager.Config.BottomButtonsRowSize != 0)
					ImGui.SameLine();
			}
			if (PluginServices.Context.IsGlamingAtDresser) {
				if (GuiHelpers.GameButton(UldBundle.CircleLargeCheckbox, "ApplyCurrentPendingPlateToGlamourPreview##CurrentGear", $"Apply current portable plate ({ConfigurationManager.Config.SelectedCurrentPlate + 1}) to current glamour dresser plate", SizeGameCircleIcons)) {
					if(PluginServices.Glamaholic.IsInitialized() && PluginServices.Context.IsGlamingAtDresser) {
						var plate = PluginServices.ApplyGearChange.GetCurrentPlate();
						if(plate != null) {
							PluginServices.Glamaholic.ApplyPlate(plate.Value);
						}
					} else {
						PluginServices.ApplyGearChange.ExecuteChangesOnSelectedPlate(true);
					}
				}
				index++;
				if(index % ConfigurationManager.Config.BottomButtonsRowSize != 0)
					ImGui.SameLine();
			}


		} catch (Exception e) {
			PluginLog.Error(e, "Error during render of DrawBottomButtons");
		} finally {
			ImGui.EndGroup();
			ImGui.PopStyleVar();
		}
	}

	private IDalamudTextureWrap? RadioActive = null;
	private IDalamudTextureWrap? RadioInActive = null;
	private void DrawPlateSelector() {
		GearSets.FetchGearSets();

		ImGui.BeginGroup();
		ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(0));
		try
		{
			RadioActive = PluginServices.ImageGuiCrop.GetPart(UldBundle.MiragePlateRadioSelected);
			RadioInActive = PluginServices.ImageGuiCrop.GetPart(UldBundle.MiragePlateRadio);

			var radioOiriginalSize = (RadioInActive?.Size ?? Vector2.One) * ConfigurationManager.Config.IconSizeMult;
			var radioSize = radioOiriginalSize * new Vector2(0.75f, 0.85f);
			//var radioSize = RadioInActive.Item4 * new Vector2(0.75f, 0.85f);

			ushort maxPlates = (ushort)(Storage.PlateNumber + ConfigurationManager.Config.NumberOfFreePendingPlates + 1u);
			bool anythingHovered = false;

			var questionMarkPos = ImGui.GetCursorPos() + new Vector2(radioSize.X, - (SizeGameCircleIcons.Y * 0.05f));
			DrawPlateButton(ushort.MaxValue, radioSize, ref anythingHovered, maxPlates);
			var nextPlatesPos = ImGui.GetCursorPos();

			ImGui.SetCursorPos(questionMarkPos);
			GuiHelpers.GameButton(UldBundle.CircleLargeQuestionMark, "HelpHint##PlateSelector##ContextMenu##CurrentGear",
				$"Plate: Referring to the {Storage.PlateNumber} plates from the game." +
				$"\nSandBox Plate: not saved" +
				$"\nFree Plate: independent plates, saved",SizeGameCircleIcons * new Vector2(0.75f));

			ImGui.SetCursorPos(nextPlatesPos);

			ImGui.BeginGroup();
			try {
				for (ushort plateNumber = 0; plateNumber < maxPlates; plateNumber++)
				{
					DrawPlateButton(plateNumber, radioSize, ref anythingHovered, maxPlates);
				}
				if (!anythingHovered) PlateSlotButtonHovering = null;
			} catch (Exception f){
				PluginLog.Warning(f, "error during drawing plate buttons");
			} finally {
				ImGui.EndGroup();
			}

		}
		catch (Exception e)
		{
			PluginLog.Warning(e, "Error during drawing PlateSelector");
		}
		finally
		{
			ImGui.PopStyleVar();
		}

		if(ConfigurationManager.Config.BottomButtonAnchor == BottomButtonAnchorMode.BelowPlateSelector) {
			DrawBottomButtons();
		}

		ImGui.EndGroup();


	}
	private void DrawPlateButton(ushort plateNumber, Vector2 radioSize,ref bool anythingHovered, ushort maxPlates)
	{
		var isSandboxPlate = plateNumber == ushort.MaxValue;
		var isFreePlate = plateNumber + 1 > Storage.PlateNumber;
		var isActive = ConfigurationManager.Config.SelectedCurrentPlate == plateNumber;
		var imageInfo = isActive ? RadioActive : RadioInActive;

		int plateNumberForHuman = isFreePlate ? (plateNumber + 1 - Storage.PlateNumber) : plateNumber + 1;


		// fixed vars (could be moved outside of the loop)
		var fontSize = 28f * ConfigurationManager.Config.IconSizeMult;
		var textOffset = new Vector2(28f, -36f);
		if (ConfigurationManager.Config.CurrentGearPortablePlateJobIcons) textOffset += new Vector2(-10f, 0);
		var textPlacementFreePOffset = new Vector2(12.5f, 0f) * ConfigurationManager.Config.IconSizeMult;
		var textPlacement2 = (textOffset * ConfigurationManager.Config.IconSizeMult) + (isFreePlate ? textPlacementFreePOffset : Vector2.Zero);
		// end of fixed vars

		Vector4? roleColor = null;
		Vector4? roleColor1 = null;
		if (ConfigurationManager.Config.CurrentGearPortablePlateJobBgColors || ConfigurationManager.Config.CurrentGearPortablePlateJobIcons) {
			roleColor1 = GearSets.RelatedGearSetClassJobCategoryColor(plateNumber);
			if (ConfigurationManager.Config.CurrentGearPortablePlateJobBgColors && roleColor1 != null) roleColor = roleColor1 + new Vector4(0.6f, 0.6f, 0.6f, -0.1f);
		}

		var tint = PlateSlotButtonHovering == plateNumber ? ConfigurationManager.Config.PlateSelectorHoverColor : roleColor??ConfigurationManager.Config.PlateSelectorRestColor;
		if (isActive) tint = ConfigurationManager.Config.PlateSelectorActiveColor;
		if (imageInfo != null) ImGui.Image(imageInfo.Handle, radioSize, Vector2.Zero, Vector2.One, tint);
		var clicked = ImGui.IsItemClicked();
		var hovering = ImGui.IsItemHovered();
		if (ImGui.BeginPopupContextItem($"{plateNumber}##PlateSelector##ContextMenu##CurrentGear")) {
			ContextMenuPlateSelector(plateNumber);
			ImGui.EndPopup();
		}
		GuiHelpers.Tooltip(() => {
			var plateName = $"{(isFreePlate ? "Free " : "")}Plate {plateNumberForHuman}";
			if(isSandboxPlate) plateName = "SandBox Plate";
			GuiHelpers.TextWithFont(plateName, GuiHelpers.Font.BubblePlateNumber);
			if (!isFreePlate) GearSets.RelatedGearSetNamesImgui(plateNumber);
			ImGui.Spacing();
		});

		if (ConfigurationManager.Config.CurrentGearPortablePlateJobIcons && GearSets.TryGetClassJobIconTextureForPlate(plateNumber, out var classJobTexture)) {
			var cjt_ratio = 0.8f;
			var cjt_p_min = ImGui.GetCursorScreenPos() + new Vector2(radioSize.X - (radioSize.Y * 0.8f), - radioSize.Y + (radioSize.Y * ((1 - cjt_ratio)/2)));
			var cjt_p_max = cjt_p_min + new Vector2(radioSize.Y * cjt_ratio);

			var jobIconColor1 = !ConfigurationManager.Config.CurrentGearPortablePlateJobBgColors ? roleColor1 ?? new Vector4(0, 0, 0, 1) : new Vector4(1, 1, 1, 1);
			var jobIconColor = jobIconColor1 + new Vector4(0.1f, 0.1f, 0.1f, -0.35f);

			ImGui.GetWindowDrawList().AddImage(classJobTexture.GetWrapOrEmpty().Handle, cjt_p_min, cjt_p_max, new(0), new(1), ImGui.ColorConvertFloat4ToU32(jobIconColor));
		}

		var spacer = plateNumberForHuman < 10 ? " " : "";
		string plateText = $"{spacer}{plateNumberForHuman}";
		if(isSandboxPlate) plateText = "";
		GuiHelpers.TextWithFontDrawlist(
			plateText,
			GuiHelpers.Font.Radio,
			ConfigurationManager.Config.PlateSelectorColorRadio,
			fontSize,
			textPlacement2);

		if (clicked) {
			// Change selected plate
			PluginServices.ApplyGearChange.changeCurrentPendingPlate(plateNumber);
		}
		if (hovering) {
			// save hovered button for later
			anythingHovered = true;
			PlateSlotButtonHovering = plateNumber;
		}
		if ((plateNumber + 1) % ConfigurationManager.Config.NumberofPendingPlateNextColumn == 0 && plateNumber + 1 != maxPlates) {
			ImGui.EndGroup();
			ImGui.SameLine();

			var cp = ImGui.GetCursorPos();
			// this optimizes space but overlapping sucks
			// ImGui.SetCursorPosX(cp.X - (radioSize.X * 0.2f));
			// ImGui.SetCursorPosY(cp.Y + (radioSize.Y * 0.22f));
			// this aligns stuff
			ImGui.SetCursorPosX(cp.X - (radioSize.X * 0.15f));
			ImGui.SetCursorPosY(cp.Y);
			ImGui.BeginGroup();
		}
	}

	private static SlotEx? HoveredSlot = null;
	private void DrawSlots() {
		if (PluginServices.Storage.DisplayPage != null && ConfigurationManager.Config.DisplayPlateItems.Items.Count == 0) return;
		ImGui.BeginGroup();

		try {
			InventoryItemSet plateItems = new(); ;


			//if (PluginServices.Context.IsGlamingAtDresser && PluginServices.Storage.DisplayPage != null) {
			//	This would be the case where CurrentGear window reflects the changes on actuall dresser, it is only visual and not useful
			//	plateItems = ConfigurationManager.Config.DisplayPlateItems;
			//} else {
			CheckPendingPlateItems();
				if (ConfigurationManager.Config.PendingPlateItemsCurrentChar.TryGetValue(ConfigurationManager.Config.SelectedCurrentPlate, out var plateItems2)) {
					plateItems = plateItems2;
				} else plateItems = Gathering.EmptyGlamourPlate();
			//}

			ImGui.BeginGroup();
			bool isTooltipActive = false;
			int i = 0;
			foreach (var slot in SlotOrder.List()) {
				i++;
				if(i == SlotOrder.SplitBeforeIndex()) {
					ImGui.EndGroup();
					ImGui.SameLine();
					ImGui.BeginGroup();
				}

				if(slot.IsGlasses   () && !ConfigurationManager.Config.EnableGlasses   ) continue;
				if(slot.IsHairstyles() && !ConfigurationManager.Config.EnableHairStyles) continue;

				var item = plateItems.GetSlot(slot);

				bool isHovered = slot == HoveredSlot;
				bool wasHovered = isHovered;
				isHovered |= GearBrowser.SelectedSlot == slot;
                item ??= slot.ToZeroItem();

                bool iconClicked = item.DrawIcon(ref isHovered, ref isTooltipActive, out bool clickedMiddle, out bool clickedStain, slot, ContextMenuCurrent);

				if (isHovered)
					HoveredSlot = slot;
				else if (!isHovered && wasHovered)
					HoveredSlot = null;
				if (iconClicked) {
					PluginServices.ApplyGearChange.ExecuteCurrentItem(slot);
				}
				if (clickedMiddle && item != null)
					PluginServices.ApplyGearChange.ExecuteCurrentContextRemoveItem(item, slot);
				if (clickedStain)
				{
					Plugin.GetInstance().GearBrowser.SwitchToDyesMode();
					PluginServices.ApplyGearChange.OpenBrowserAndUncollapse();
				}
			}

		} catch (Exception ex) {
			PluginLog.Error(ex, "Error in DrawSlots");
		} finally {
			ImGui.EndGroup();

			if(ConfigurationManager.Config.BottomButtonAnchor == BottomButtonAnchorMode.BelowSlots) {
				DrawBottomButtons();
			}

			ImGui.EndGroup();
		}
	}
	private void ContextMenuCurrent(IIconable iconable, SlotEx? slot) {
		if(iconable is not InventoryItem item) return;

		if (ImGui.Selectable("Remove Item Image from Plate"))
			PluginServices.ApplyGearChange.ExecuteCurrentContextRemoveItem(item,slot);

		if (ImGui.Selectable("Dye")) {


			if (slot.HasValue) PluginServices.ApplyGearChange.SelectCurrentSlot(slot.Value);
			PluginServices.ApplyGearChange.DyePickerRefreshNewItem(item,false);
			Plugin.GearBrowser.SetColorPicker(item);
			Plugin.GetInstance().GearBrowser.SwitchToDyesMode();
		}

		if (ImGui.Selectable("Remove Dye"))
			PluginServices.ApplyGearChange.ExecuteCurrentContextRemoveDye(item);

	}
	private bool IsCurrentFreePlate = ConfigurationManager.Config.SelectedCurrentPlate + 1 > Storage.PlateNumber;
	private string FormattedNameCurrentPlate()
		=> FormattedPlateName(ConfigurationManager.Config.SelectedCurrentPlate);
	private static string FormattedPlateName(ushort plateNumber) {
		if(plateNumber == ushort.MaxValue)
			return $"Plate Sandbox";

		string prefix;
		int number;

		var isTargetFreePlate = plateNumber + 1 > Storage.PlateNumber;
		if (isTargetFreePlate) {
			prefix = "Free plate";
			number = plateNumber - Storage.PlateNumber + 1;
		} else {
			prefix = "Plate";
			number = plateNumber + 1;
		}

		return $"{prefix} #{number}";
	}
	private void ContextMenuPlateSelector(ushort plateNumber) {
		if(!ConfigurationManager.Config.PendingPlateItemsCurrentChar.TryGetValue(plateNumber, out var set)) {
			return;
		}


		// show some info
		ImGui.TextDisabled($"{FormattedPlateName(plateNumber)}");
		ImGui.NewLine();

		// button: cleanup every items on the plate
		if (GuiHelpers.IconButtonHoldConfirm(FontAwesomeIcon.Broom, $"Remove every items from this plate ({FormattedPlateName(plateNumber)})", default, $"##{plateNumber}##clear##PlateSelector##CurrentGear")) {
			set.EmptyAllItemsToNull();
			set.ApplyAppearance();
		}
		ImGui.SameLine();


		// button: if not the same plate, offer to swap
		var isSamePlate = ConfigurationManager.Config.SelectedCurrentPlate == plateNumber;
		if(isSamePlate) ImGui.BeginDisabled();
		if (GuiHelpers.IconButtonTooltip(FontAwesomeIcon.ArrowRightArrowLeft, $"Swap contents of current [{FormattedNameCurrentPlate()}] with contents of [{FormattedPlateName(plateNumber)}]", default, $"##{plateNumber}##swapWithCurrent##PlateSelector##CurrentGear")) {
			var currentSet = PluginServices.ApplyGearChange.GetCurrentPlate();
			if (currentSet != null) {
				ConfigurationManager.Config.PendingPlateItemsCurrentChar[ConfigurationManager.Config.SelectedCurrentPlate] = set.Copy();
				ConfigurationManager.Config.PendingPlateItemsCurrentChar[plateNumber] = currentSet.Value.Copy();
				ConfigurationManager.Config.SelectedCurrentPlate = plateNumber;
			}
		}
		if(isSamePlate) ImGui.EndDisabled();

		// button: export set to glamourer
		ImGui.NewLine();
		if (PluginServices.Context.GlamourerState && ImGui.Selectable("Export Design to Glamourer")) {
			// create a mini window to write the name
			MiniWindow.Create(
				$"Design Name to Glamourer##{plateNumber}##ExportName##PlateSelector##CurrentGear",
				() => MiniWindowAskNameForExportSet(plateNumber, (name) => {
					PluginServices.Glamourer.AddDesignFromItemSet(set, name, out var createdGuid);
					PluginLog.Debug($"Created design {createdGuid}");
				})
			);
		}
		var glamaholicState = PluginServices.Glamaholic.IsInitialized();
		if (glamaholicState && ImGui.Selectable("Export Plate to Glamaholic")) {
			// create a mini window to write the name
			MiniWindow.Create(
				$"Plate Name to Glamaholic##{plateNumber}##ExportName##PlateSelector##CurrentGear",
				() => MiniWindowAskNameForExportSet(plateNumber, (name) => {
					PluginServices.Glamaholic.ExportTo(set, name);
				})
			);
		}
		if (glamaholicState && ImGui.Selectable("Export to Clipboard (Glamaholic Import format)")) {
			set.ToGlamaholicJson(FormattedPlateName(plateNumber)).ToClipboard();
		}
		if (glamaholicState && ImGui.Selectable("Apply to Glamour Dresser through Glamaholic")) {
			set.ApplyToVanillaGlamourDresserPlate();
		}
	}

	private static bool? MiniWindowAskNameForExportSet(ushort plateNumber, Action<string> execute) {
		string name = "";
		var submitted = false;

		// a label
		ImGui.Text("name");
		ImGui.SameLine();

		// input
		ImGui.SetNextItemWidth(ImGui.GetFontSize() * 20);
		ImGui.SetKeyboardFocusHere();
		submitted |= ImGui.InputText($"##InputName##NameDesignWindow##{plateNumber}##ExportName##PlateSelector##CurrentGear", ref name, 255, ImGuiInputTextFlags.EnterReturnsTrue);
		ImGui.SameLine();

		// the Ok button
		submitted |= ImGui.Button($"Ok##NameDesignWindow##{plateNumber}##ExportName##PlateSelector##CurrentGear");

		// if submitting, send the signals
		if (submitted) {
			execute.Invoke(name);
			return false; // close
		}
		return null;
	}

	private static void CheckPendingPlateItems() {
		if (ConfigurationManager.Config.PendingPlateItemsCurrentChar == null || !ConfigurationManager.Config.PendingPlateItemsCurrentChar.Any()) {
			ConfigurationManager.Config.PendingPlateItemsCurrentChar = new();
			for (ushort i = 0; i < Storage.PlateNumber; i++) {
				ConfigurationManager.Config.PendingPlateItemsCurrentChar[i] = new();
			}
		}
	}
	public static IApplicable? SelectedInventoryItem() {
		if(GearBrowser.SelectedSlot != null && ConfigurationManager.Config.PendingPlateItemsCurrentChar.TryGetValue(ConfigurationManager.Config.SelectedCurrentPlate, out var set)) {
			return set.GetSlot((SlotEx)GearBrowser.SelectedSlot);
		}
		return null;
	}

	public enum BottomButtonAnchorMode : byte {
		Bottom,
		BelowSlots,
		BelowPlateSelector,
	}
	private void DrawChildren() {

		if(ConfigurationManager.Config.BottomButtonAnchor == BottomButtonAnchorMode.Bottom) {
			DrawBottomButtons();
		}

		// if (!Plugin.GetInstance().DyePicker.IsOpen && Plugin.GetInstance().DyePicker.MustDraw) Plugin.GetInstance().DyePicker.IsOpen = true;

	}
}
