using Content.Client.Eui;
using Content.Shared._WW.Roles;
using Content.Shared.Eui;

namespace Content.Client._WW.Roles;

/// <summary>
/// Client side of the faction roster window.
/// </summary>
public sealed class FactionRosterEui : BaseEui
{
    private readonly FactionRosterWindow _window;

    /// <summary>
    /// Builds the window and wires its buttons to roster messages.
    /// </summary>
    public FactionRosterEui()
    {
        _window = new FactionRosterWindow();
        _window.OnClose += () => SendMessage(new CloseEuiMessage());
        _window.OnRefresh += () => SendMessage(new FactionRosterRefreshMessage());
        _window.OnSetRank += (user, rank, grant) => SendMessage(new FactionRosterSetRankMessage(user, rank, grant));
        _window.OnMovePin += (user, promote) => SendMessage(new FactionRosterPinMessage(user, promote));
        _window.OnRecruit += target => SendMessage(new FactionRosterRecruitMessage(target));
    }

    /// <inheritdoc/>
    public override void HandleState(EuiStateBase state)
    {
        if (state is FactionRosterEuiState cast)
            _window.Populate(cast);
    }

    /// <inheritdoc/>
    public override void Opened()
    {
        base.Opened();
        _window.OpenCentered();
    }

    /// <inheritdoc/>
    public override void Closed()
    {
        base.Closed();
        _window.Close();
    }
}
