// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/Motd/MOTDCommands.cs
using Content.Shared._WW.CCVar;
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
/// An admin command that sets the pictures shown in the Message of the Day window.
/// </summary>
[AdminCommand(AdminFlags.Admin)]
public sealed partial class SetMotdImageCommand : LocalizedCommands
{
    [Dependency] private IAdminLogManager _adminLogManager = default!;
    [Dependency] private IConfigurationManager _configurationManager = default!;

    public override string Command => "set-motd-image";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var player = shell.Player;

        if (args.Length == 0)
        {
            _configurationManager.SetCVar(WWCVars.MotdImages, "");
            shell.WriteLine(Loc.GetString("cmd-set-motd-image-cleared"));
            _adminLogManager.Add(LogType.Chat, LogImpact.Low,
                $"{(player == null ? "LOCALHOST" : player.Channel.UserName):Player} cleared the MOTD pictures.");
            return;
        }

        var paths = new List<string>();
        foreach (var arg in args)
        {
            var path = MOTDSystem.NormalizeImagePath(arg);
            if (path == null)
            {
                shell.WriteError(Loc.GetString("cmd-set-motd-image-invalid", ("path", arg)));
                return;
            }

            paths.Add(path);
        }

        if (paths.Count > MOTDSystem.MaxImages)
        {
            shell.WriteError(Loc.GetString("cmd-set-motd-image-too-many", ("max", MOTDSystem.MaxImages)));
            return;
        }

        _configurationManager.SetCVar(WWCVars.MotdImages, string.Join(';', paths));

        shell.WriteLine(Loc.GetString("cmd-set-motd-image-set", ("images", string.Join(", ", paths))));
        _adminLogManager.Add(LogType.Chat, LogImpact.Low,
            $"{(player == null ? "LOCALHOST" : player.Channel.UserName):Player} set the MOTD pictures to \"{string.Join(", ", paths)}\".");
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return CompletionResult.FromHint(Loc.GetString("cmd-set-motd-image-hint"));
    }
}
