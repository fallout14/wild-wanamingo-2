// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_RMC14/Mortar/MortarUI.cs
using Robust.Shared.Serialization;



namespace Content.Shared._RMC14.Mortar;



[Serializable, NetSerializable]

public enum MortarUiKey

{

    Key,

}



[Serializable, NetSerializable]

public sealed class MortarSetBuiMsg(Vector2i target, Vector2i dial) : BoundUserInterfaceMessage

{

    public Vector2i Target = target;

    public Vector2i Dial = dial;

}



/// <summary>
/// Toggles the user's view between their body and the impact camera this mortar last put down.
/// </summary>
[Serializable, NetSerializable]
public sealed class MortarCameraBuiMsg : BoundUserInterfaceMessage;


