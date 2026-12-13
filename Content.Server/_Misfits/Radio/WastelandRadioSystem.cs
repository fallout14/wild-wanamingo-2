// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Radio/WastelandRadioSystem.cs
using Content.Shared._Misfits.Radio;
using Content.Shared.Radio;
using Robust.Shared.Prototypes;

namespace Content.Server._Misfits.Radio;

/// <summary>
/// Gates the public Wasteland radio channel: it only works while every radio tower is switched on, and admins can
/// turn it off for the server session. Faction and broadcast channels are never affected.
/// </summary>
public sealed partial class WastelandRadioSystem : EntitySystem
{
    /// <summary>
    /// The public channel this system gates.
    /// </summary>
    private static readonly ProtoId<RadioChannelPrototype> WastelandChannel = "F14WastelandGlobal";

    /// <summary>
    /// True unless an admin disabled the channel for this server session.
    /// </summary>
    public bool Enabled { get; private set; } = true;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RadioSendAttemptEvent>(OnRadioSendAttempt);
    }

    /// <summary>
    /// Turns the channel on or off until the server restarts.
    /// </summary>
    public void SetEnabled(bool enabled)
    {
        Enabled = enabled;
    }

    private void OnRadioSendAttempt(ref RadioSendAttemptEvent args)
    {
        if (args.Channel.ID != WastelandChannel)
            return;

        if (!Enabled || !AreAllRadioTowersActivated())
            args.Cancelled = true;
    }

    /// <summary>
    /// True when at least one tower exists and every tower is on. A map with no tower has no public radio.
    /// </summary>
    private bool AreAllRadioTowersActivated()
    {
        var foundTower = false;
        var query = EntityQueryEnumerator<RadioTowerComponent>();
        while (query.MoveNext(out _, out var tower))
        {
            foundTower = true;
            if (!tower.Activated)
                return false;
        }

        return foundTower;
    }
}
