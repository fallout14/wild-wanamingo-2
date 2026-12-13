// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/Motd/MOTDCommands.cs
using System.Linq;
using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Server.Chat.Managers;
using Content.Shared.Administration;
using Content.Shared.CCVar;
using Content.Shared.Database;
using Robust.Shared.Configuration;
using Robust.Shared.Console;

namespace Content.Server._Misfits.Motd;

/// <summary>
/// An admin command that removes the poll attached to the Message of the Day.
/// </summary>
[AdminCommand(AdminFlags.Admin)]
public sealed partial class ClearMotdPollCommand : LocalizedCommands
{
    [Dependency] private IAdminLogManager _adminLogManager = default!;
    [Dependency] private IEntityManager _entityManager = default!;

    public override string Command => "clear-motd-poll";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var motdSystem = _entityManager.EntitySysManager.GetEntitySystem<MOTDSystem>();
        if (motdSystem.Poll == null)
        {
            shell.WriteLine(Loc.GetString("cmd-clear-motd-poll-no-poll"));
            return;
        }

        motdSystem.ClearPoll();

        shell.WriteLine(Loc.GetString("cmd-clear-motd-poll-cleared"));
        _adminLogManager.Add(LogType.Chat, LogImpact.Low,
            $"{(shell.Player == null ? "LOCALHOST" : shell.Player.Channel.UserName):Player} cleared the MOTD poll.");
    }
}
