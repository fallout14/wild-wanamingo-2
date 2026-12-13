// WW: client command that opens a file picker and uploads admin audio to play around the admin.
using Robust.Shared.Console;

namespace Content.Client._Misfits.Administration.Audio;

/// <summary>
/// <c>playlocalaudio</c>: uploads an audio file and plays it around the admin's own entity. The server checks the
/// Fun admin flag.
/// </summary>
public sealed partial class PlayLocalAudioCommand : LocalizedEntityCommands
{
    [Dependency] private LoreMasterAudioClientSystem _audio = default!;

    public override string Command => "playlocalaudio";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        _ = _audio.PromptAndUpload(false);
    }
}
