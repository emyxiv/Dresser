
using System.Numerics;

namespace Dresser.Interfaces {
    public interface IApplicable : IIconable {
        public bool IsModdable() => this is IModdable;
        public bool IsModdableAndModded() => this is IModdable m && m.IsModded();
        abstract public string? FormattedName();

    }
}