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
/// Prints or sets the Message of the Day. Acts as an alias for <see cref="GetMotdCommand"/> or <see cref="SetMotdCommand"/> depending on the number of arguments given.
/// </summary>
[AnyCommand]
public sealed partial class MOTDCommand : LocalizedCommands
{
    [Dependency] private IAdminManager _adminManager = default!;

    public override string Command => "motd";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var player = shell.Player;
        if (args.Length < 1 || (player != null && !_adminManager.HasAdminFlag(player, AdminFlags.Admin)))
            shell.ConsoleHost.ExecuteCommand(shell.Player, "get-motd");
        else
            shell.ConsoleHost.ExecuteCommand(shell.Player, $"set-motd {string.Join(" ", args)}");
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        var player = shell.Player;
        if (player != null && !_adminManager.HasAdminFlag(player, AdminFlags.Admin))
            return CompletionResult.Empty;
        if (args.Length == 1)
            return CompletionResult.FromHint(Loc.GetString("cmd-set-motd-hint-head"));
        return CompletionResult.FromHint(Loc.GetString("cmd-set-motd-hint-cont"));
    }
}
