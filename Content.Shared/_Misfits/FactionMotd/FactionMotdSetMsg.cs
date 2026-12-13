// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/FactionMotd/FactionMotdMessages.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.FactionMotd;

[Serializable, NetSerializable]
public sealed class FactionMotdSetMsg : EntityEventArgs
{
    public string Text = string.Empty;
}
