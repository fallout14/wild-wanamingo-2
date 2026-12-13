// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_RMC14/Mortar/MortarShellLandEvent.cs
using Robust.Shared.Map;

namespace Content.Shared._RMC14.Mortar;

[ByRefEvent]
public readonly record struct MortarShellLandEvent(EntityCoordinates Coordinates, EntityUid? Mortar = null);
