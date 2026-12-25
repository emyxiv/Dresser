
using System;
using System.Numerics;

using Dresser.Enums;
using Dresser.Models;

namespace Dresser.Interfaces {
    public interface IIconable {
        public bool IsModdable() => this is IModdable;
        public bool IsModdableAndModded() => this is IModdable m && m.IsModded();
        abstract public string? FormattedName();


        // BrowserIndex Methods
        abstract public BrowserIndex ToBrowserIndex();
        abstract IconType ToIconType();
        public bool IsFavorite() {
            return ConfigurationManager.Config.FavoriteItems.Contains(this.ToBrowserIndex());
        }
        public void FavoriteAdd() => ConfigurationManager.Config.FavoriteItems.Add(this.ToBrowserIndex());
        public void FavoriteRemove() => ConfigurationManager.Config.FavoriteItems.Remove(this.ToBrowserIndex());
        public void FavoriteToggle() {
            if (IsFavorite()) {
                FavoriteRemove();
            } else {
                FavoriteAdd();
            }
        }

        // SlotIcon Methods
        abstract uint IconId();
        abstract SlotEx? ToSlotEx();
        abstract bool IsFaddingInBrowser();
        abstract bool IsValidId();

        // Draw Slot
        abstract bool DrawIcon(ref bool isHovered, ref bool isTooltipActive, out bool clickedMiddle, out bool clickedStain, SlotEx? emptySlot = null, Action<IIconable, SlotEx?>? contextAction = null, float sizeMod = 1);
        abstract void DrawIcon();

    }

}
