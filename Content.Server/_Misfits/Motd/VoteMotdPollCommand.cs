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
/// A command usable by any player which votes in the Message of the Day poll, or prints its results.
/// </summary>
[AnyCommand]
public sealed partial class VoteMotdPollCommand : LocalizedCommands
{
    [Dependency] private IEntityManager _entityManager = default!;

    public override string Command => "motd-vote";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var motdSystem = _entityManager.EntitySysManager.GetEntitySystem<MOTDSystem>();

        if (args.Length == 0)
        {
            motdSystem.TrySendPoll(shell);
            return;
        }

        if (shell.Player is not { } player)
        {
            shell.WriteError(Loc.GetString("shell-only-players-can-run-this-command"));
            return;
        }

        if (!int.TryParse(args[0], out var option))
        {
            shell.WriteError(Loc.GetString("cmd-motd-vote-not-a-number", ("option", args[0])));
            return;
        }

        switch (motdSystem.Vote(player, option))
        {
            case MotdVoteResult.NoPoll:
                shell.WriteError(Loc.GetString("cmd-motd-vote-no-poll"));
                return;
            case MotdVoteResult.InvalidOption:
                shell.WriteError(Loc.GetString("cmd-motd-vote-invalid-option",
                    ("option", option),
                    ("max", motdSystem.Poll?.Options.Count ?? 0)));
                return;
            case MotdVoteResult.Voted:
                shell.WriteLine(Loc.GetString("cmd-motd-vote-cast",
                    ("number", option),
                    ("option", GetOption(motdSystem, option))));
                break;
            case MotdVoteResult.Changed:
                shell.WriteLine(Loc.GetString("cmd-motd-vote-changed",
                    ("number", option),
                    ("option", GetOption(motdSystem, option))));
                break;
        }

        motdSystem.BroadcastMotd(open: false);
        motdSystem.TrySendPoll(shell, sendWindow: false);
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length != 1)
            return CompletionResult.Empty;

        var motdSystem = _entityManager.EntitySysManager.GetEntitySystem<MOTDSystem>();
        if (motdSystem.Poll is not { } poll)
            return CompletionResult.Empty;

        var options = new List<string>();
        for (var i = 1; i <= poll.Options.Count; i++)
            options.Add(i.ToString());

        return CompletionResult.FromOptions(options);
    }

    /// <summary>
    /// Gets the text of a 1-based option, falling back to the number if the poll changed underneath us.
    /// </summary>
    private static string GetOption(MOTDSystem motdSystem, int option)
    {
        return motdSystem.Poll is { } poll && option >= 1 && option <= poll.Options.Count
            ? poll.Options[option - 1]
            : option.ToString();
    }
}
