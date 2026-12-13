// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/SuicideVest/SuicideVestComponent.cs
// Changed for Wild Wanamingo: F14 prototype IDs, IED sound moved to /Audio/Misfits, docs added.
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Misfits.SuicideVest;

/// <summary>
/// Explosive vest. The wearer gets an action that arms it on a countdown; once armed nobody can take it off.
/// Linking a signal to its Trigger port turns it into a remote-detonated vest and takes the wearer's action away.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SuicideVestComponent : Component
{
    /// <summary>
    /// Countdown in seconds once the wearer arms the vest.
    /// </summary>
    [DataField]
    public float Delay = 4f;

    /// <summary>
    /// Countdowns the alt-verb cycles between.
    /// </summary>
    [DataField]
    public List<float> DelayOptions = new() { 4f, 10f, 15f };

    /// <summary>
    /// Shortest countdown allowed, also used for remote detonation. The detonate sound plays when this much is left.
    /// </summary>
    [DataField]
    public float MinDelay = 4f;

    /// <summary>
    /// Played once when the countdown reaches <see cref="MinDelay"/>.
    /// </summary>
    [DataField]
    public SoundSpecifier? DetonateSound = new SoundPathSpecifier("/Audio/Misfits/IED/detonate.ogg");

    /// <summary>
    /// Action given to the wearer to arm the vest.
    /// </summary>
    [DataField]
    public EntProtoId DetonateAction = "F14ActionSuicideVestDetonate";

    /// <summary>
    /// The wearer's arm action, while they have one.
    /// </summary>
    [DataField]
    public EntityUid? ActionEntity;

    /// <summary>
    /// Who is wearing the vest in the outer clothing slot.
    /// </summary>
    [DataField]
    public EntityUid? Wearer;

    /// <summary>
    /// Armed or already gone off; it cannot be removed or re-armed.
    /// </summary>
    [DataField]
    public bool Triggered;

    /// <summary>
    /// Seconds left on the countdown, or null when it is not counting down.
    /// </summary>
    [DataField]
    public float? TimeRemaining;

    /// <summary>
    /// Whether the detonate sound already played for this countdown.
    /// </summary>
    [DataField]
    public bool DetonateSoundPlayed;
}
