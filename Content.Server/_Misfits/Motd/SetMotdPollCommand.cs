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
/// An admin command that attaches a poll to the Message of the Day.
/// </summary>
[AdminCommand(AdminFlags.Admin)]
public sealed partial class SetMotdPollCommand : LocalizedCommands
{
    [Dependency] private IAdminLogManager _adminLogManager = default!;
    [Dependency] private IChatManager _chatManager = default!;
    [Dependency] private IEntityManager _entityManager = default!;

    public override string Command => "set-motd-poll";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var raw = string.Join(" ", args).Trim();
        if (raw.Length == 0)
        {
            shell.WriteError(Loc.GetString("cmd-set-motd-poll-usage"));
            return;
        }

        if (shell.Player != null && _chatManager.MessageCharacterLimit(shell.Player, raw))
            return; // check function prints its own error response

        // The question comes first, then every option is separated by a pipe: "question | option | option"
        var parts = raw.Split('|').Select(part => part.Trim()).ToArray();
        if (parts.Length < 3 || parts[0].Length == 0)
        {
            shell.WriteError(Loc.GetString("cmd-set-motd-poll-usage"));
            return;
        }

        var question = parts[0];
        var options = parts.Skip(1).ToArray();
        if (options.Any(string.IsNullOrEmpty))
        {
            shell.WriteError(Loc.GetString("cmd-set-motd-poll-empty"));
            return;
        }

        if (options.Length > MotdPoll.MaxOptions)
        {
            shell.WriteError(Loc.GetString("cmd-set-motd-poll-too-many-options", ("max", MotdPoll.MaxOptions)));
            return;
        }

        _entityManager.EntitySysManager.GetEntitySystem<MOTDSystem>().SetPoll(question, options);

        shell.WriteLine(Loc.GetString("cmd-set-motd-poll-set", ("question", question), ("count", options.Length)));
        _adminLogManager.Add(LogType.Chat, LogImpact.Low,
            $"{(shell.Player == null ? "LOCALHOST" : shell.Player.Channel.UserName):Player} set the MOTD poll to \"{question}\" with {options.Length} option(s): {string.Join(", ", options)}");
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return CompletionResult.FromHint(Loc.GetString("cmd-set-motd-poll-hint"));
    }
}
