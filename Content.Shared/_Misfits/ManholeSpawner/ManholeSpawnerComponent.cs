// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/ManholeSpawner/ManholeSpawnerComponent.cs
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.ManholeSpawner;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ManholeSpawnerComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool Open = true;

    [DataField]
    public List<EntProtoId> Prototypes = [];

    [DataField]
    public uint IntervalSeconds = 20;

    [DataField]
    public float Chance = 1f;

    [DataField]
    public int MinimumEntitiesSpawned = 1;

    [DataField]
    public int MaximumEntitiesSpawned = 2;

    /// <summary>
    /// 0 means always.
    /// </summary>
    [DataField]
    public float ActivationRange = 30f;

    /// <summary>
    /// Max living mobs this spawner has released, tracked by marker rather than a range scan.
    /// </summary>
    [DataField]
    public int MaxAliveNearby = 6;

    // Client needs these for the sprite.
    [DataField]
    public string OpenState = "manhole_open";

    [DataField]
    public string ClosedState = "manhole_closed";

    [DataField]
    public float PryTime = 2f;

    /// <summary>
    /// When to next attempt a spawn, not saved.
    /// </summary>
    public TimeSpan CheckTime;

    /// <summary>
    /// Mobs this spawner released that are still counted, not networked or saved.
    /// </summary>
    public int AliveCount;
}
