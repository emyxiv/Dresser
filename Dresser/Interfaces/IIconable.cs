
using System.Numerics;

using Dresser.Enums;

namespace Dresser.Interfaces {
    public interface IIconable {

        // BrowserIndex Methods
        abstract uint IndexUint();
        abstract string? IndexString();

        // SlotIcon Methods
        abstract uint IconId();
        abstract SlotEx? ToSlotEx();
        abstract bool IsFaddingInBrowser();
        abstract bool IsValidId();

    }

}
