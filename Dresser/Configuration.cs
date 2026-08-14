using CriticalCommonLib.Enums;
using CriticalCommonLib.Extensions;
using CriticalCommonLib.Models;

using Dalamud.Configuration;

using Dresser.Logic;
using Dresser.Models;
using Dresser.Gui;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using InventoryItem = Dresser.Models.InventoryItem;
using static Dresser.Gui.GearBrowser;
using System.Text.Json.Serialization;

using Dresser.Enums;
using Dresser.Interop.Agents;

namespace Dresser {
	[Serializable]
	public class Configuration : IPluginConfiguration {
		public Configuration() {
		}
		public void Load() {
			LoadFilterInventoryCategory();
			LoadAdditionaltems();
			SortOrder = InventoryItemOrder.Defaults();
			MarkReloaded();
		}
		public int Version { get; set; } = 0;

		public bool Debug = false;
		public bool EnablePenumbraModding = false;
		public bool ForceStandaloneAppearanceApply = true;
		public bool DebugDisplayModedInTitleBar = false;
		public bool DebugLogForTroubleshooting = false;
		public bool EnableVerboseGlamourerIpc = false;

		public bool GlamourerChangesReflectedOnDresser = false; 

		public InventoryItemSet DisplayPlateItems { get; set; } = new();
		[Obsolete]
		public Dictionary<ushort, InventoryItemSet> PendingPlateItems { get; set; } = new();
		[JsonIgnore]
		public Dictionary<ushort, InventoryItemSet> PendingPlateItemsCurrentChar {
			get {
				if (PendingPlateItemsAllChar.TryGetValue(PluginServices.Context.LocalPlayerCharacterId, out var result) && result != null)
					return result;
				else {

#pragma warning disable CS0612 // Type or member is obsolete
					if (PendingPlateItems.Count != 0) {
						PendingPlateItemsAllChar[PluginServices.Context.LocalPlayerCharacterId] = PendingPlateItems;
						return PendingPlateItemsAllChar[PluginServices.Context.LocalPlayerCharacterId];
					}
#pragma warning restore CS0612 // Type or member is obsolete
					else {
						return new();
					}
				}
			} set {
				if(!PendingPlateItemsAllChar.ContainsKey(PluginServices.Context.LocalPlayerCharacterId)) {
					PendingPlateItemsAllChar.Add(PluginServices.Context.LocalPlayerCharacterId, new());
				}
				PendingPlateItemsAllChar[PluginServices.Context.LocalPlayerCharacterId] = value;
			}
		}
		[JsonIgnore]
		public InventoryItemSet PendingPlateCurrentCharPlate { get {
				if (PendingPlateItemsCurrentChar.TryGetValue(this.SelectedCurrentPlate, out var result))
					return result;
				else
					return new();
			} set {
				PendingPlateItemsCurrentChar[this.SelectedCurrentPlate] = value;
			}
		}
		public Dictionary<ulong, Dictionary<ushort, InventoryItemSet>> PendingPlateItemsAllChar = new();
		public ushort NumberOfFreePendingPlates { get; set; } = 19;
		public ushort NumberofPendingPlateNextColumn { get; set; } = 20;
		public ushort SelectedCurrentPlate { get; set; } = 0;
		public bool CurrentGearPortablePlateJobIcons = true;
		public bool SelectCurrentGearsetOnOpenCurrentGearWindow = false;
		public bool CurrentGearPortablePlateJobBgColors = false;
		public GlamourPlateSlot CurrentGearSelectedSlot = GlamourPlateSlot.Body;
		public bool CurrentGearKtkEnablePreview = true;

		public bool OfferApplyAllPlatesOnDresserOpen = false;
		public bool OfferOverwritePendingPlatesAfterApplyAll = false;
		public BehaviorOnOpen BehaviorOnOpen = BehaviorOnOpen.SandboxPlateWithWearingGlam;


		public bool CurrentGearDisplayGear = false;
		public bool CurrentGearDisplayHat = true;
		public bool CurrentGearDisplayWeapon = true;
		public bool CurrentGearDisplayVisor = true;

		public Vector2 DyePickerDyeSize = new(30);
		public bool DyePickerKeepApplyOnNewItem = false;

		public bool WindowsHotkeysAllowAfterLoosingFocus = false;
		public bool WindowsHotkeysPasstoGame = false;
		public bool GearBrowserSourceHideEmpty = true;

		// Help popup
		public bool CollapsibleIntroductionDisclaimer = true;
		public bool CollapsibleStarterTips = true;
		public bool CollapsibleGeneralInformation = true;
		public bool CollapsibleOtherTips = true;
		public bool CollapsibleKnownIssues = true;

		// ---- Style Variables ----
		public bool EnableCustomTheme = true;
		public float StyleVariableFramePadding = 10f;
		public float StyleVariableItemSpacing = 15f;
		public float StyleVariableWindowPadding = 15f;

		public float StyleVariableFrameRounding = 10f;
		public float StyleVariableFrameBorderSize = 3f;
		public float StyleVariableScrollbarSize = 7f;
		public float StyleVariableWindowRounding = 10f;
		public float StyleVariableWindowBorderSize = 3f;

		// ---- Colors ----
		// frames
		public Vector4 CollectionColorBackground = new Vector4(113, 98, 119, 200) / 255;
		public Vector4 CollectionColorBorder = (new Vector4(116, 123, 98, 255) / 255 * 0.4f) + new Vector4(0, 0, 0, 1);
		public Vector4 CollectionColorScrollbar = (new Vector4(116, 123, 98, 255) / 255 * 0.2f) + new Vector4(0, 0, 0, 1);
		public Vector4 ColorIconImageTintDisabled = new(1, 1, 1, 0.5f);
		public Vector4 ColorIconImageTintEnabled = Vector4.One;
		public Vector4 ColorFilteredIndicator = new Vector4(237, 107, 89, 255) / 255;

		// plate selector
		public Vector4 PlateSelectorRestColor = new(1, 1, 1, 0.70f);
		public Vector4 PlateSelectorHoverColor = new(1, 1, 1, 1);
		public Vector4 PlateSelectorActiveColor = new(1, 0.95f, 0.8f, 1);
		public Vector4 PlateSelectorColorTitle = (new Vector4(116, 123, 98, 255) / 255 * 0.3f) + new Vector4(0, 0, 0, 1);
		public Vector4 PlateSelectorColorRadio = ((new Vector4(116, 123, 98, 255) / 255 * 0.3f) * new Vector4(1, 1, 1, 0)) + new Vector4(0, 0, 0, 0.70f);

		// text and icons
		public Vector4 ColorGood                = new Vector4(124, 236, 56, 255) / 255;
		public Vector4 ColorGoodLight           = new Vector4(180, 244, 170, 255) / 255;
		public Vector4 ColorBad                 = new Vector4(237, 107, 89, 255) / 255;
		public Vector4 ColorGrey                = new Vector4(199, 198, 197, 255) / 255;
		public Vector4 ColorGreyDark            = new Vector4(199, 198, 197, 255) / 255 / 1.1f;
		public Vector4 ColorBronze              = new Vector4(240, 223, 191, 255) / 255;
		public Vector4 ModdedItemWatermarkColor = new Vector4(240, 161, 223, 15) / 255;
		public Vector4 ModdedItemColor          = new Vector4(223, 101, 240, 255) / 255;

		// dye picker
		public Vector4 DyePickerHighlightSelection    = new Vector4(240, 161, 223, 15) / 255;
		public Vector4 DyePickerDye1Or2SelectedBg     = new Vector4(1f, 0.8f, 0.45f, 1f);
		public Vector4 DyePickerDye1Or2SelectedColor  = new Vector4(0f, 0f, 0f, 1f);

		// browser
		public Vector4 BrowserVerticalTabButtonsBg     = new Vector4(47, 53, 75, 255) / 255;


		// gear browser remember
		public float IconSizeMult { get; set; } = 1.0f;
		public bool FadeIconsIfNotHiddingTooltip = false;
		public bool IconTooltipShowDev = false;
		public bool ShowImagesInBrowser = true;
		public bool ShowItemTooltipsSources = true;
		public bool ShowItemTooltipsSourcesNotObtained = true;
		public List<uint> FilterClassJobCategories = [];
		public JobFilterType filterCurrentJobFilterType = JobFilterType.All;
		public bool filterCurrentRace = true;
		public bool filterGlamourSetsOnly = false;
		public bool filterHideCashShop = false;
		public bool filterHideNoSource = false;
		public bool filterHideOwned = false;
		public bool filterOrnateObtained = false;
		public Vector2 filterEquipLevel = new(1, PluginServices.Storage.MaxEquipLevel);
		public Vector2 filterItemLevel = new(1, PluginServices.Storage.MaxItemLevel);
		public byte? filterRarity = null;

		public Dictionary<InventoryCategory, bool> FilterInventoryCategory { get; set; } = new();
		public float FilterInventoryCategoryColumnDistribution { get; set; } = 1.5f;
		public int FilterInventoryCategoryColumnNumber { get; set; } = 1;
		public int FilterInventoryTypeColumnNumber { get; set; } = 1;
		public float GearBrowserSideBarSizePercent { get; set; } = 0.33f;
		public bool GearBrowserSideBarHide = false;
		public DisplayMode GearBrowserDisplayMode { get; set; } = DisplayMode.SidebarOnRight;
		public HashSet<TagLink> ItemTags = [];
		public HashSet<Tag> SavedTags = [];
		public Dictionary<uint, int> FilterTagStates = []; // tagId -> state: 1=include, -1=exclude, 0=neutral
		public TagFilterCombineMode FilterTagCombineMode = TagFilterCombineMode.Any; // How to combine multiple include tags

		public void LoadFilterInventoryCategory() {
			//PluginLog.Debug($"FilterInventoryCategory: cc:{FilterInventoryCategory.Count} nc:{GearBrowser.AllowedCategories.Count} dc:{this.FilterInventoryCategory.Select(i => i.Key).Except(GearBrowser.AllowedCategories).Count()}");
			if (this.FilterInventoryCategory.Count != GearBrowser.AllowedCategories.Count || this.FilterInventoryCategory.Select(i => i.Key).Except(GearBrowser.AllowedCategories).Count() != 0) {
				var oldFilterInventoryCategory = this.FilterInventoryCategory.Copy();
				this.FilterInventoryCategory = GearBrowser.AllowedCategories.ToDictionary(c => c, c => {
					if (oldFilterInventoryCategory != null && oldFilterInventoryCategory.TryGetValue(c, out bool d) && d)
						return d;
					return c == InventoryCategory.GlamourChest || c == InventoryCategory.Armoire;
				});
			}
		}


		public Dictionary<InventoryType, bool> FilterInventoryType { get; set; } = new();
		public void LoadAdditionaltems() {
			//PluginLog.Debug($"FilterInventoryType: cc:{FilterInventoryType.Count} nc:{Storage.FilterNames.Sum(k => k.Value.Count)} dc:{this.FilterInventoryType.Select(i => i.Key).Except(Storage.FilterNames.SelectMany(v => v.Value.Keys)).Count()}");
			if (this.FilterInventoryType.Count != PluginServices.Storage.FilterNames.Sum(k => k.Value.Count) || this.FilterInventoryType.Select(i => i.Key).Except(PluginServices.Storage.FilterNames.SelectMany(v => v.Value.Keys)).Count() != 0) {
				var oldFilterInventoryType = this.FilterInventoryType.Copy();
				this.FilterInventoryType = PluginServices.Storage.FilterNames.SelectMany(v => v.Value.Keys).ToDictionary(it => it, it => {
					if (oldFilterInventoryType != null && oldFilterInventoryType.TryGetValue(it, out bool d) && d)
						return d;
					return false;
				});
			}
		}
		/// <summary>
		/// Attempt to get a config by its field name
		/// </summary>
		/// <typeparam name="T">The type of the field, must match the actual field type</typeparam>
		/// <param name="nameOfField">The fields to get, usually directly nameof(Configuration.TheField)</param>
		/// <param name="value">Output of the value, default on failure</param>
		/// <returns>True on success</returns>
		public static bool TryGetConfig<T>(string? nameOfField, out T? value) {
			value = default;
			if(nameOfField == null) return false;
			var fieldInfo = typeof(Configuration).GetField(nameOfField);
			if (fieldInfo == null) return false;
			var valueGet = fieldInfo.GetValue(ConfigurationManager.Config);
			if (valueGet == null || valueGet.GetType() != typeof(T)) return false;
			value = (T)valueGet;
			return true;
		}
		/// <summary>
		/// Attempt to set a config by its field name
		/// </summary>
		/// <typeparam name="T">The type of the field, must match the actual field type</typeparam>
		/// <param name="nameOfField">The fields to get, usually directly nameof(Configuration.TheField)</param>
		/// <param name="newValue">The value to set the config to</param>
		/// <returns>True on success</returns>
		public static bool TrySetConfig<T>(string? nameOfField, T newValue) {
			if(nameOfField == null) return false;
			var fieldInfo = typeof(Configuration).GetField(nameOfField);
			if (fieldInfo == null) return false;
			var valueGet = fieldInfo?.GetValue(ConfigurationManager.Config);
			if (valueGet == null || valueGet.GetType() != typeof(T)) return false;

			fieldInfo?.SetValue(ConfigurationManager.Config, newValue);
			return true;
		}
		public bool FilterSourceCollapse = true;
		public bool FilterAdditionalCollapse = false;
		public bool FilterAdvancedCollapse = true;
		public bool FilterTagsCollapse = false;
		public bool FilterSortCollapse = true;

		public List<(InventoryItemOrder.OrderMethod Method, InventoryItemOrder.OrderDirection Direction)>? SortOrder = null;
		public Dictionary<string, List<(InventoryItemOrder.OrderMethod Method, InventoryItemOrder.OrderDirection Direction)>>? SavedSortOrders = null;


		// Penumbra

		public bool PenumbraUseModListCollection = false;
		public string PenumbraCollectionModList = "Dresser Mod List";


		public List<InventoryItem> PenumbraModdedItems = new List<InventoryItem>();
		public List<(string Path, string Name)> PenumbraModsBlacklist = new();
		public List<string> PenumbraModsBlacklistByPath = new();
		public List<string> PenumbraModsWhitelistByPath = new();
		public HashSet<(string Path, uint ItemId)> PenumbraModsBlacklistByItemId = new();

		// inventory tool stuff
		public bool AutoSave { get; set; } = true;
		public float AutoSaveMinutes { get; set; } = 5f;

		public bool SaveBackgroundFilter { get; set; } = false;
		public string? ActiveBackgroundFilter { get; set; } = null;

		// Experimental: use KamiToolKit native UI instead of ImGui
		public bool EnableKtk { get; set; } = false;
		public bool UseNativeCurrentGear { get; set; } = false;
		public bool UseNativeGearBrowser { get; set; } = false;
		public bool KtkDebugDualView { get; set; } = false;
        public Vector4 PreviewAgentAmbientLightingColor = new(0.820f, 0.359f, 0.751f, 0.038f); // new(0.743f, 0.794f, 0.962f, 0.4f);
        public Vector4 PreviewAgentDirectionalLightingColor = new(0.489f, 0.561f, 0.737f, 0.863f); // new(0.904f, 0.842f, 0.492f, 0.522f);
        public Vector2 PreviewAgentDirectionalLightingAngle  = new(73, 5); // new(137, 43);
        public ushort PreviewAgentBackground = 8;
        public ushort PreviewAgentPose = 1;
        public ushort PreviewAgentExpression = 1;
        public float PreviewAgentZoom = 100f;
        public Vector2 PreviewAgentHeadDirection = new(0,0);
        public Vector2 PreviewAgentEyeDirection = new(0,0);

		public void MarkReloaded() {
			if (!SaveBackgroundFilter) {
				ActiveBackgroundFilter = null;
			}
		}

		public delegate void ConfigurationChangedDelegate();
		public event ConfigurationChangedDelegate? ConfigurationChanged;

		/// Migrations
		public void Migrate() {
			LoadFilterInventoryCategory();
			LoadAdditionaltems();
		}

		public void Save() {
			ConfigurationChanged?.Invoke();
		}
	}
}
