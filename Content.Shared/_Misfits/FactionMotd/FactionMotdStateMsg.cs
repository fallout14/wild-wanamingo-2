// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/FactionMotd/FactionMotdMessages.cs
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.FactionMotd;

[Serializable, NetSerializable]
public sealed class FactionMotdStateMsg : EntityEventArgs
{
    public bool InFaction;

    public string FactionName = string.Empty;
    public Color FactionColor = Color.White;

    public string Text = string.Empty;

    public string? Author;

    public DateTime? UpdatedAt;

    public bool CanEdit;

    public bool OnSpawn;

    public string? Status;

    public bool StatusIsError;
}
