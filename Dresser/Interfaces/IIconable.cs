
using System;
using System.Numerics;

using Dresser.Enums;
using Dresser.Models;

namespace Dresser.Interfaces {
    public interface IIconable {

        // BrowserIndex Methods
        abstract uint IndexUint();
        abstract string? IndexString();
        public BrowserIndex ToBrowserIndex() =>  BrowserIndex.FromIIconable(this);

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
