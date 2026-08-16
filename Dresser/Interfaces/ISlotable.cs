
using System.Numerics;

namespace Dresser.Interfaces {
    public interface ISlotable : IIconable, IApplicable {
        abstract public bool IsAppearanceDifferent(ISlotable? item2);
        abstract public ISlotable Clone();
        abstract public uint Id();

    }
}