// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Buckle/NoSelfUnbuckleComponent.cs
// #Misfits Change /Add:/ Prevent self-unbuckling from selected strap entities.
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Misfits.Buckle;

/// <summary>
/// On a strap: whoever is buckled into it cannot unbuckle themselves; someone else has to.
/// </summary>
[RegisterComponent]
public sealed partial class NoSelfUnbuckleComponent : Component
{
    /// <summary>
    /// Popup shown when the buckled entity tries to free itself.
    /// </summary>
    [DataField]
    public LocId Popup = "buckle-component-no-self-unbuckle-message";
}