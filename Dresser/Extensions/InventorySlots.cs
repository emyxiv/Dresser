using CriticalCommonLib.Extensions;

using Dresser.Enums;
using Dresser.Interfaces;
using Dresser.Interop.Agents;
using Dresser.Logic;
using Dresser.Models;

using System;
using System.Collections.Generic;
using System.Linq;

using static Dresser.Services.Storage;

using CriticalInventoryCategory = CriticalCommonLib.Models.InventoryCategory;
using CriticalInventoryType = CriticalCommonLib.Enums.InventoryType;

namespace Dresser.Extensions {
	public static class SlotsEnumExtensions {
		public static Penumbra.GameData.Enums.EquipSlot ToPenumbraEquipSlot(this SlotEx slot) {
			return slot switch {
				SlotEx.MainHand => Penumbra.GameData.Enums.EquipSlot.MainHand,
				SlotEx.OffHand => Penumbra.GameData.Enums.EquipSlot.OffHand,
				SlotEx.Head => Penumbra.GameData.Enums.EquipSlot.Head,
				SlotEx.Body => Penumbra.GameData.Enums.EquipSlot.Body,
				SlotEx.Hands => Penumbra.GameData.Enums.EquipSlot.Hands,
				SlotEx.Legs => Penumbra.GameData.Enums.EquipSlot.Legs,
				SlotEx.Feet => Penumbra.GameData.Enums.EquipSlot.Feet,
				SlotEx.Ears => Penumbra.GameData.Enums.EquipSlot.Ears,
				SlotEx.Neck => Penumbra.GameData.Enums.EquipSlot.Neck,
				SlotEx.Wrists => Penumbra.GameData.Enums.EquipSlot.Wrists,
				SlotEx.RightRing => Penumbra.GameData.Enums.EquipSlot.RFinger,
				SlotEx.LeftRing => Penumbra.GameData.Enums.EquipSlot.LFinger,
				_ => throw new Exception($"Unidentified SlotEx: {slot}")
			};
		}
		public static SlotEx ToSlotEx(this Penumbra.GameData.Enums.EquipSlot slot) {
			return slot switch {
				Penumbra.GameData.Enums.EquipSlot.MainHand => SlotEx.MainHand,
				Penumbra.GameData.Enums.EquipSlot.OffHand => SlotEx.OffHand,
				Penumbra.GameData.Enums.EquipSlot.Head => SlotEx.Head,
				Penumbra.GameData.Enums.EquipSlot.Body => SlotEx.Body,
				Penumbra.GameData.Enums.EquipSlot.Hands => SlotEx.Hands,
				Penumbra.GameData.Enums.EquipSlot.Legs => SlotEx.Legs,
				Penumbra.GameData.Enums.EquipSlot.Feet => SlotEx.Feet,
				Penumbra.GameData.Enums.EquipSlot.Ears => SlotEx.Ears,
				Penumbra.GameData.Enums.EquipSlot.Neck => SlotEx.Neck,
				Penumbra.GameData.Enums.EquipSlot.Wrists => SlotEx.Wrists,
				Penumbra.GameData.Enums.EquipSlot.RFinger => SlotEx.RightRing,
				Penumbra.GameData.Enums.EquipSlot.LFinger => SlotEx.LeftRing,
				_ => throw new Exception($"Unidentified EquipSlot: {slot}")
			};
		}
		public static SlotEx? ToSlotExOrNull(this Penumbra.GameData.Enums.EquipSlot slot) {
			try {
				return slot.ToSlotEx();
			}
			catch (Exception) {
				PluginLog.Debug($"Failed to to convert Glamourer EquipSlot [{slot}] to Dresser's, nulling it");
				return null;
			}
		}

		public static string ToFormattedName(this CriticalInventoryType type) {
			if ((InventoryTypeExtra)type >= InventoryTypeExtra.AllItems) return ((InventoryTypeExtra)type).ToString().AddSpaceBeforeCapital();
			return type switch {
				CriticalInventoryType.Bag0 => "Block: [1]",
				CriticalInventoryType.Bag1 => "Block: [2]",
				CriticalInventoryType.Bag2 => "Block: [3]",
				CriticalInventoryType.Bag3 => "Block: [4]",

				//CriticalInventoryType.GearSet0 => "",
				//CriticalInventoryType.GearSet1 => "",

				//CriticalInventoryType.Currency => "",
				//CriticalInventoryType.Crystal => "",
				//CriticalInventoryType.Mail => "",
				//CriticalInventoryType.KeyItem => "",
				//CriticalInventoryType.HandIn => "",
				//CriticalInventoryType.DamagedGear => "",
				//CriticalInventoryType.UNKNOWN_2008 => "",
				//CriticalInventoryType.Examine => "",

				//Custom
				//CriticalInventoryType.Armoire => "",
				//CriticalInventoryType.GlamourChest => "",
				//CriticalInventoryType.FreeCompanyCurrency => "",

				CriticalInventoryType.ArmoryOff => "Off Hand",
				CriticalInventoryType.ArmoryHead => "Head",
				CriticalInventoryType.ArmoryBody => "Body",
				CriticalInventoryType.ArmoryHand => "Hands",
				CriticalInventoryType.ArmoryWaist => "Waist",
				CriticalInventoryType.ArmoryLegs => "Legs",
				CriticalInventoryType.ArmoryFeet => "Feet",
				CriticalInventoryType.ArmoryEar => "Ears",
				CriticalInventoryType.ArmoryNeck => "Neck",
				CriticalInventoryType.ArmoryWrist => "Wrists",
				CriticalInventoryType.ArmoryRing => "Rings",

				CriticalInventoryType.ArmorySoulCrystal => "Soul Crystal",
				CriticalInventoryType.ArmoryMain => "Main Hand",

				CriticalInventoryType.SaddleBag0 => "Block: [1]",
				CriticalInventoryType.SaddleBag1 => "Block: [2]",
				//CriticalInventoryType.PremiumSaddleBag0 => "",
				//CriticalInventoryType.PremiumSaddleBag1 => "",

				CriticalInventoryType.RetainerBag0 => "Block: [1]",
				CriticalInventoryType.RetainerBag1 => "Block: [2]",
				CriticalInventoryType.RetainerBag2 => "Block: [3]",
				CriticalInventoryType.RetainerBag3 => "Block: [4]",
				CriticalInventoryType.RetainerBag4 => "Block: [5]",
				CriticalInventoryType.RetainerBag5 => "Block: [6]",
				CriticalInventoryType.RetainerBag6 => "Block: [7]",
				//CriticalInventoryType.RetainerEquippedGear => "",
				//CriticalInventoryType.RetainerGil => "",
				//CriticalInventoryType.RetainerCrystal => "",
				//CriticalInventoryType.RetainerMarket => "",

				CriticalInventoryType.FreeCompanyBag0 => "Block: [1]",
				CriticalInventoryType.FreeCompanyBag1 => "Block: [2]",
				CriticalInventoryType.FreeCompanyBag2 => "Block: [3]",
				CriticalInventoryType.FreeCompanyBag3 => "Block: [4]",
				CriticalInventoryType.FreeCompanyBag4 => "Block: [5]",
				CriticalInventoryType.FreeCompanyBag5 => "Block: [6]",
				CriticalInventoryType.FreeCompanyBag6 => "Block: [7]",
				CriticalInventoryType.FreeCompanyBag7 => "Block: [8]",
				CriticalInventoryType.FreeCompanyBag8 => "Block: [9]",
				CriticalInventoryType.FreeCompanyBag9 => "Block: [10]",
				CriticalInventoryType.FreeCompanyBag10 => "Block: [11]",
				//CriticalInventoryType.FreeCompanyGil => "",
				//CriticalInventoryType.FreeCompanyCrystal => "",

				_ => type.ToString().AddSpaceBeforeCapital()
			};
		}
		public static string ToFriendlyName(this CriticalInventoryCategory cat) {
			return cat switch {
				CriticalInventoryCategory.CharacterBags => "Inventory",
				CriticalInventoryCategory.RetainerBags => "Retainers Inventory",
				CriticalInventoryCategory.RetainerEquipped => "Retainers Equipped",
				CriticalInventoryCategory.RetainerMarket => "Retainers Market",
				_ => cat.FormattedName()
			};
		}
		public static SlotEx ToSlotEx(this GlamourPlateSlot slot) {
			// keep it switch in case we want to change the values
			return slot switch {
				GlamourPlateSlot.MainHand  => SlotEx.MainHand,
				GlamourPlateSlot.OffHand   => SlotEx.OffHand,
				GlamourPlateSlot.Head      => SlotEx.Head,
				GlamourPlateSlot.Body      => SlotEx.Body,
				GlamourPlateSlot.Hands     => SlotEx.Hands,
				GlamourPlateSlot.Legs      => SlotEx.Legs,
				GlamourPlateSlot.Feet      => SlotEx.Feet,
				GlamourPlateSlot.Ears      => SlotEx.Ears,
				GlamourPlateSlot.Neck      => SlotEx.Neck,
				GlamourPlateSlot.Wrists    => SlotEx.Wrists,
				GlamourPlateSlot.RightRing => SlotEx.RightRing,
				GlamourPlateSlot.LeftRing  => SlotEx.LeftRing,
				_                          => throw new Exception($"Unidentified GlamourPlateSlot: {slot}")
			};
		}
		public static GlamourPlateSlot ToGlamourPlateSlot(this SlotEx slot) {
			return slot switch {
				SlotEx.MainHand  => GlamourPlateSlot.MainHand,
				SlotEx.OffHand   => GlamourPlateSlot.OffHand,
				SlotEx.Head      => GlamourPlateSlot.Head,
				SlotEx.Body      => GlamourPlateSlot.Body,
				SlotEx.Hands     => GlamourPlateSlot.Hands,
				SlotEx.Legs      => GlamourPlateSlot.Legs,
				SlotEx.Feet      => GlamourPlateSlot.Feet,
				SlotEx.Ears      => GlamourPlateSlot.Ears,
				SlotEx.Neck      => GlamourPlateSlot.Neck,
				SlotEx.Wrists    => GlamourPlateSlot.Wrists,
				SlotEx.RightRing => GlamourPlateSlot.RightRing,
				SlotEx.LeftRing  => GlamourPlateSlot.LeftRing,
				SlotEx.Glasses   => throw new Exception($"Uable to convert {slot} into GlamouPlateSlot"),
				SlotEx.HairStyle => throw new Exception($"Uable to convert {slot} into GlamouPlateSlot"),
				_                     => throw new Exception($"Unidentified GlamourPlateSlot: {slot}")
			};
		}
		public static List<SlotEx> SlotsExGlamourPlateSlotAble()
			=> [.. Enum.GetValues<SlotEx>().Where(s=>s.IsGlamourPlateSlotAble())];
		public static bool IsGlamourPlateSlotAble(this SlotEx slot) {
			return slot != SlotEx.Glasses && slot != SlotEx.HairStyle;
		}
		public static bool IsNotGlamourPlateSlotAble(this SlotEx slot) {
			return slot == SlotEx.Glasses || slot == SlotEx.HairStyle;
		}
		public static bool IsColorable(this SlotEx slot) {
			return slot != SlotEx.Glasses;
		}
		public static bool IsGlasses(this SlotEx slot) {
			return slot == SlotEx.Glasses;
		}
		public static bool IsHairstyles(this SlotEx slot) {
			return slot == SlotEx.HairStyle;
		}
		public static ISlotable ToZeroItem(this SlotEx slot) {
			return slot switch {
				SlotEx.Glasses => InventoryGlasses.Zero,
				SlotEx.HairStyle => InventoryHairStyle.Zero,
				_ => InventoryItem.Zero,
			};
		}

	}
}
