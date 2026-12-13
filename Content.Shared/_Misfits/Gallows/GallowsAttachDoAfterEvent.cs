// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Gallows/GallowsAttachDoAfterEvent.cs
using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Gallows;

[Serializable, NetSerializable]
public sealed partial class GallowsAttachDoAfterEvent : SimpleDoAfterEvent { }
