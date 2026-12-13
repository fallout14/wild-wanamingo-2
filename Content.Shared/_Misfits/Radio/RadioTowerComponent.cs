// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Radio/RadioTowerComponent.cs
namespace Content.Shared._Misfits.Radio;

/// <summary>
/// A map-placed radio tower. Every tower on the server must be switched on before the public Wasteland radio
/// channel works.
/// </summary>
[RegisterComponent]
public sealed partial class RadioTowerComponent : Component
{
    /// <summary>
    /// Whether a player has brought this tower online this round.
    /// </summary>
    [DataField]
    public bool Activated;
}
