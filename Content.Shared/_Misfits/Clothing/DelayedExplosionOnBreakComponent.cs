// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Clothing/CombustionEngineComponent.cs
using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Clothing;

[RegisterComponent, NetworkedComponent]
public sealed partial class DelayedExplosionOnBreakComponent : Component
{
    [DataField]
    public float Delay = 3f;

    [DataField]
    public bool Triggered;

    /// <summary>
    /// Whether the wearer was already warned that the suit is venting steam.
    /// </summary>
    [DataField]
    public bool SteamWarned;
}
