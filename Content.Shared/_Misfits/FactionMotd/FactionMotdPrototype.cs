// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/FactionMotd/FactionMotdPrototype.cs
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared._Misfits.FactionMotd;

[Prototype]
public sealed partial class FactionMotdPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public Color Color = Color.White;

    [DataField]
    public List<ProtoId<DepartmentPrototype>> Departments = new();

    [DataField]
    public List<ProtoId<JobPrototype>> Jobs = new();

    [DataField]
    public List<ProtoId<JobPrototype>> ExcludedJobs = new();

    [DataField(required: true)]
    public List<ProtoId<JobPrototype>> Leadership = new();
}
