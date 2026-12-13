// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_RMC14/Mortar/MortarFiredEvent.cs
using Robust.Shared.Serialization;

namespace Content.Shared._RMC14.Mortar;

[Serializable, NetSerializable]
public sealed class MortarFiredEvent(NetEntity mortar) : EntityEventArgs
{
    public readonly NetEntity Mortar = mortar;
}
