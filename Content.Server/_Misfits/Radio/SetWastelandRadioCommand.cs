// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Administration/Commands/SetWastelandRadioCommand.cs
// Changed for Wild Wanamingo: LocalizedCommands with FTL strings.
using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Misfits.Radio;

/// <summary>
/// Turns the public Wasteland radio channel on or off for this server session.
/// </summary>
[AdminCommand(AdminFlags.Admin)]
public sealed partial class SetWastelandRadioCommand : LocalizedEntityCommands
{
    [Dependency] private WastelandRadioSystem _radio = default!;

    /// <inheritdoc/>
    public override string Command => "setwastelandradio";

    /// <inheritdoc/>
    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length > 1)
        {
            shell.WriteError(Loc.GetString("cmd-setwastelandradio-help"));
            return;
        }

        var enabled = !_radio.Enabled;
        if (args.Length == 1 && !bool.TryParse(args[0], out enabled))
        {
            shell.WriteError(Loc.GetString("cmd-setwastelandradio-invalid"));
            return;
        }

        _radio.SetEnabled(enabled);
        shell.WriteLine(Loc.GetString(enabled ? "cmd-setwastelandradio-enabled" : "cmd-setwastelandradio-disabled"));
    }

    /// <inheritdoc/>
    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1
            ? CompletionResult.FromHintOptions(new[] { "true", "false" }, Loc.GetString("cmd-setwastelandradio-hint"))
            : CompletionResult.Empty;
    }
}
