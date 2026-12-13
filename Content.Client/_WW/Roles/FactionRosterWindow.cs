// Rebuilt from fallout14-template's FactionRosterWindow (https://github.com/fallout14/fallout14-template):
// Content.Client/_Misfits/FactionRoster/FactionRosterWindow.xaml.cs
using System.Numerics;
using Content.Shared._WW.Roles;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Network;

namespace Content.Client._WW.Roles;

/// <summary>
/// The faction roster: a row per member with a toggle per rank and pin buttons, then nearby recruits.
/// </summary>
public sealed class FactionRosterWindow : DefaultWindow
{
    private readonly BoxContainer _list;
    private readonly Label _status;

    /// <summary>The refresh button was pressed.</summary>
    public event Action? OnRefresh;

    /// <summary>A rank toggle was pressed: member, rank index, grant.</summary>
    public event Action<NetUserId, int, bool>? OnSetRank;

    /// <summary>A pin button was pressed: member, promote.</summary>
    public event Action<NetUserId, bool>? OnMovePin;

    /// <summary>A recruit button was pressed.</summary>
    public event Action<NetEntity>? OnRecruit;

    /// <summary>
    /// Builds the empty window.
    /// </summary>
    public FactionRosterWindow()
    {
        MinSize = new Vector2(640, 420);
        var root = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        var top = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
        _status = new Label { HorizontalExpand = true, ClipText = true };
        var refresh = new Button { Text = Loc.GetString("faction-roster-refresh") };
        refresh.OnPressed += _ => OnRefresh?.Invoke();
        top.AddChild(_status);
        top.AddChild(refresh);
        root.AddChild(top);

        _list = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        scroll.AddChild(_list);
        root.AddChild(scroll);
        Contents.AddChild(root);
    }

    /// <summary>
    /// Redraws the window from the server's state.
    /// </summary>
    public void Populate(FactionRosterEuiState state)
    {
        Title = state.Title;
        _status.Text = state.Loading ? Loc.GetString("faction-roster-loading") : state.Status ?? string.Empty;
        _list.RemoveAllChildren();

        _list.AddChild(new Label
        {
            Text = Loc.GetString("faction-roster-members", ("count", state.Members.Count)),
            StyleClasses = { "LabelHeading" },
        });
        foreach (var member in state.Members)
        {
            _list.AddChild(MemberRow(state, member));
        }

        if (state.Candidates.Count == 0)
            return;

        _list.AddChild(new Label
        {
            Text = Loc.GetString("faction-roster-recruits"),
            StyleClasses = { "LabelHeading" },
            Margin = new Thickness(0, 8, 0, 0),
        });
        foreach (var candidate in state.Candidates)
        {
            var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
            row.AddChild(new Label { Text = candidate.Name, HorizontalExpand = true });
            var recruit = new Button { Text = Loc.GetString("faction-roster-recruit", ("rank", state.Ranks[0])) };
            recruit.OnPressed += _ => OnRecruit?.Invoke(candidate.Entity);
            row.AddChild(recruit);
            _list.AddChild(row);
        }
    }

    private Control MemberRow(FactionRosterEuiState state, FactionRosterMember member)
    {
        var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 4 };
        var name = member.OnDuty is { } duty
            ? Loc.GetString("faction-roster-on-duty", ("name", member.Name), ("job", duty))
            : member.Name;
        row.AddChild(new Label { Text = name, HorizontalExpand = true, ClipText = true });

        for (var i = 0; i < state.Ranks.Count; i++)
        {
            var rank = i;
            var toggle = new Button
            {
                Text = state.Ranks[i],
                ToggleMode = true,
                Pressed = member.Held[i],
                Disabled = !member.CanChange[i],
                ToolTip = Loc.GetString(member.Held[i] ? "faction-roster-revoke-tip" : "faction-roster-grant-tip"),
            };
            toggle.OnToggled += args => OnSetRank?.Invoke(member.User, rank, args.Pressed);
            row.AddChild(toggle);
        }

        if (member.Pin is { } pin)
        {
            row.AddChild(new Label { Text = pin, Margin = new Thickness(6, 0, 2, 0) });
            var down = new Button { Text = "▼", Disabled = !member.CanDemotePin };
            down.OnPressed += _ => OnMovePin?.Invoke(member.User, false);
            var up = new Button { Text = "▲", Disabled = !member.CanPromotePin };
            up.OnPressed += _ => OnMovePin?.Invoke(member.User, true);
            row.AddChild(down);
            row.AddChild(up);
        }

        return row;
    }
}
