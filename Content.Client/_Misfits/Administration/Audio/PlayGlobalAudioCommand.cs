// WW: client command that opens a file picker and uploads admin audio for every player.
using Robust.Shared.Console;

namespace Content.Client._Misfits.Administration.Audio;

/// <summary>
/// <c>playglobalaudio</c>: uploads an audio file and plays it for every player who has admin sounds on. The server
/// checks the Fun admin flag.
/// </summary>
public sealed partial class PlayGlobalAudioCommand : LocalizedEntityCommands
{
    [Dependency] private LoreMasterAudioClientSystem _audio = default!;

    public override string Command => "playglobalaudio";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        _ = _audio.PromptAndUpload(true);
    }
}
