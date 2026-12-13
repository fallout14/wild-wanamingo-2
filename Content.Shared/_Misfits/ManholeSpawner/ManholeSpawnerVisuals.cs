// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/ManholeSpawner/ManholeSpawnerComponent.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.ManholeSpawner;

/// <summary>
/// Appearance keys for manhole spawners.
/// </summary>
[Serializable, NetSerializable]
public enum ManholeSpawnerVisuals : byte
{
    /// <summary>
    /// True if open.
    /// </summary>
    Open,
}
