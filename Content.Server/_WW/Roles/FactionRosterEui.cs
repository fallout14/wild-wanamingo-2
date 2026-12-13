// Rebuilt from fallout14-template's FactionRosterEui (https://github.com/fallout14/fallout14-template):
// Content.Server/_Misfits/FactionRoster/FactionRosterEui.cs
using Content.Server.EUI;
using Content.Shared._WW.Roles;
using Content.Shared.Eui;

namespace Content.Server._WW.Roles;

/// <summary>
/// Server side of one leader's faction roster window.
/// </summary>
public sealed class FactionRosterEui(FactionRosterSystem system, FactionRosterPrototype roster, EntityUid viewer)
    : BaseEui
{
    /// <summary>The roster shown.</summary>
    public readonly FactionRosterPrototype Roster = roster;

    /// <summary>The leader's body.</summary>
    public readonly EntityUid Viewer = viewer;

    /// <summary>The result of the leader's last action, shown in the window.</summary>
    public string? Status;

    /// <inheritdoc/>
    public override EuiStateBase GetNewState() => system.BuildState(this);

    /// <inheritdoc/>
    public override void Opened()
    {
        base.Opened();
        system.RegisterUi(this);
        StateDirty();
    }

    /// <inheritdoc/>
    public override void Closed()
    {
        base.Closed();
        system.UnregisterUi(this);
    }

    /// <inheritdoc/>
    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);
        if (!system.IsAuthorized(Viewer, Roster))
        {
            Close();
            return;
        }

        switch (msg)
        {
            case FactionRosterRefreshMessage:
                system.LoadRoster(Roster);
                break;
            case FactionRosterSetRankMessage set:
                Status = system.SetRank(this, set.User, set.Rank, set.Grant);
                break;
            case FactionRosterPinMessage pin:
                Status = system.MovePin(this, pin.User, pin.Promote);
                break;
            case FactionRosterRecruitMessage recruit:
                Status = system.Recruit(this, recruit.Target);
                break;
        }

        StateDirty();
    }
}
