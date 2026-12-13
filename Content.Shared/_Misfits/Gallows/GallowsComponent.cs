// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Gallows/GallowsComponent.cs
// Changed for Wild Wanamingo: the too-heavy species list is a data field (WW2 has F14 super mutants and nightkin).
using Content.Shared.Damage.Prototypes;
using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Content.Shared.Chat.Prototypes;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._Misfits.Gallows;

[RegisterComponent, NetworkedComponent, Access(typeof(SharedGallowsSystem))]
public sealed partial class GallowsComponent : Component
{
    [DataField]
    public TimeSpan AttachDuration = TimeSpan.FromSeconds(4);

    [DataField]
    public float SuffocationDamagePerSecond = 6f;

    [DataField]
    public TimeSpan HangDuration = TimeSpan.FromSeconds(4);

    [DataField]
    public ProtoId<DamageTypePrototype> DamageType = "Asphyxiation";

    [DataField]
    public SoundSpecifier HangSound = new SoundPathSpecifier("/Audio/Effects/snap.ogg");

    [DataField]
    public bool Hanging;

    [DataField]
    public SoundSpecifier IdleSound = new SoundPathSpecifier("/Audio/Misfits/Effects/noose_idle.ogg");

    [DataField]
    public List<LocId> StruggleEmotes = new()
    {
        "gallows-struggle-gasp",
        "gallows-struggle-choke",
        "gallows-struggle-claw",
        "gallows-struggle-convulse",
    };

    [DataField]
    public TimeSpan StruggleCooldown = TimeSpan.FromSeconds(6);

    [DataField]
    public TimeSpan NextStruggleTime;

    [DataField]
    public FixedPoint2 CoughBloodAmount = FixedPoint2.New(5);

    [DataField]
    public TimeSpan CoughBloodCooldown = TimeSpan.FromSeconds(4);

    [DataField]
    public TimeSpan NextCoughBloodTime;

    [DataField]
    public float BlurMagnitude = 4f;

    [DataField]
    public TimeSpan StutterDuration = TimeSpan.FromMinutes(30);

    [DataField]
    public DoAfterId? AttachDoAfter;

    [DataField]
    public DoAfterId? HangDoAfter;

    [DataField]
    public bool ForceBuckle;

    /// <summary>
    /// Emote the victim is forced into when the noose goes on.
    /// </summary>
    [DataField]
    public ProtoId<EmotePrototype> AttachEmote = "Scream";

    /// <summary>
    /// Species too heavy for the noose; the gallows refuses them.
    /// </summary>
    [DataField]
    public List<ProtoId<SpeciesPrototype>> TooHeavySpecies = new() { "F14SuperMutant", "F14Nightkin" };
}
