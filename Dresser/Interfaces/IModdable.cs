
using System;
using System.Numerics;

namespace Dresser.Interfaces {
    public interface IModdable : ISlotable {

        abstract public bool IsModdedVerified();
        abstract public bool IsModded();
        abstract public string? ModName();
        abstract public string? ModDirectory();
        abstract public bool IsMod((string Path, string Name)? mod);
        abstract public (string Path, string Name)? GetMod();
        abstract public string? ModIconPath();
        abstract public string? ModModelPath();
        abstract public string? ModAuthor();
        abstract public string? ModVersion();
        abstract public string? ModWebsite();
        abstract public DateTime? ModImportTime();

    }
}