// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/ManholeSpawner/Components/SpawnedByManholeComponent.cs
using Content.Server._Misfits.ManholeSpawner;

namespace Content.Server._Misfits.ManholeSpawner.Components;

/// <summary>
/// Marks a mob as released by a manhole, so the spawner can count it without a prototype lookup.
/// </summary>
[RegisterComponent, Access(typeof(ManholeSpawnerSystem))]
public sealed partial class SpawnedByManholeComponent : Component
{
    [ViewVariables]
    public EntityUid Spawner;

    /// <summary>
    /// Cleared once this mob stops counting, so death and deletion cannot both decrement.
    /// </summary>
    [ViewVariables]
    public bool Counted = true;
}
