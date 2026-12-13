// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Client/_Misfits/Administration/LoreMasterAudioClientSystem.cs
// Changed for Wild Wanamingo: uploads start from console commands instead of the Lore Master admin tab.
using System.IO;
using System.Threading.Tasks;
using Content.Shared._Misfits.Administration.Audio;
using Content.Shared.CCVar;
using Robust.Client.Audio;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Audio;
using Robust.Shared.Configuration;
using Robust.Shared.Console;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.Client._Misfits.Administration.Audio;

/// <summary>
/// Uploads admin audio files and plays audio the server relays, without adding a permanent asset. Files are
/// mounted in an in-memory resource root just long enough to load them.
/// </summary>
public sealed partial class LoreMasterAudioClientSystem : EntitySystem
{
    [Dependency] private IResourceManager _resources = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IFileDialogManager _dialogs = default!;
    [Dependency] private IConsoleHost _console = default!;

    private static readonly ResPath RootPath = ResPath.Root / "LoreMasterAudioPlayback";

    /// <summary>
    /// Decibels for audio played around an admin's entity.
    /// </summary>
    private const float LocalVolume = -10f;

    /// <summary>
    /// Tiles from the admin's entity at which local audio fades out.
    /// </summary>
    private const float LocalMaxDistance = 16f;

    private readonly MemoryContentRoot _audioRoot = new();
    private int _nextFile;
    private bool _promptOpen;

    public override void Initialize()
    {
        base.Initialize();
        _resources.AddRoot(RootPath, _audioRoot);
        SubscribeNetworkEvent<PlayLoreMasterAudioEvent>(OnPlayLocalAudio);
        SubscribeNetworkEvent<PlayUploadedGlobalAdminAudioEvent>(OnPlayGlobalAudio);
        SubscribeNetworkEvent<AdminAudioUploadResultEvent>(OnUploadResult);
    }

    /// <summary>
    /// Opens a file picker and uploads the chosen OGG, WAV or MP3 file.
    /// </summary>
    /// <param name="global">True to play for every player, false to play around the admin's entity.</param>
    public async Task PromptAndUpload(bool global)
    {
        if (_promptOpen)
            return;

        _promptOpen = true;
        try
        {
            await using var file = await _dialogs.OpenFile(
                new FileDialogFilters(new FileDialogFilters.Group(AdminAudioFormat.Ogg,
                    AdminAudioFormat.Wav,
                    AdminAudioFormat.Mp3)),
                FileAccess.Read);

            if (file == null)
                return;

            if (file.Length > AdminAudioFormat.MaxUploadBytes)
            {
                _console.LocalShell.WriteError(Loc.GetString("f14-admin-audio-invalid"));
                return;
            }

            using var copy = new MemoryStream();
            await file.CopyToAsync(copy);
            var data = copy.ToArray();
            if (!AdminAudioFormat.TryGetExtension(data, out var extension))
            {
                _console.LocalShell.WriteError(Loc.GetString("f14-admin-audio-invalid"));
                return;
            }

            if (global)
                RaiseNetworkEvent(new UploadGlobalAdminAudioEvent(data, extension));
            else
                RaiseNetworkEvent(new UploadLoreMasterAudioEvent(data, extension));

            _console.LocalShell.WriteLine(Loc.GetString("f14-admin-audio-uploading"));
        }
        catch (IOException e)
        {
            _console.LocalShell.WriteError(e.Message);
        }
        finally
        {
            _promptOpen = false;
        }
    }

    private void OnPlayLocalAudio(PlayLoreMasterAudioEvent ev)
    {
        if (!TryGetEntity(ev.Source, out var source))
            return;

        PlayBytes(ev.Data,
            ev.Extension,
            source,
            AudioParams.Default.WithVolume(LocalVolume).WithMaxDistance(LocalMaxDistance));
    }

    private void OnPlayGlobalAudio(PlayUploadedGlobalAdminAudioEvent ev)
    {
        if (!_cfg.GetCVar(CCVars.AdminSoundsEnabled))
            return;

        PlayBytes(ev.Data, ev.Extension, null, AudioParams.Default.WithVolume(ev.Volume));
    }

    private void OnUploadResult(AdminAudioUploadResultEvent ev)
    {
        var message = Loc.GetString(ev.Message);
        if (ev.Success)
            _console.LocalShell.WriteLine(message);
        else
            _console.LocalShell.WriteError(message);
    }

    private void PlayBytes(byte[] bytes, string format, EntityUid? source, AudioParams parameters)
    {
        if (!AdminAudioFormat.TryGetExtension(bytes, out var extension, AdminAudioFormat.MaxPlaybackBytes)
            || extension != format)
        {
            return;
        }

        var relative = new ResPath($"{_nextFile++}.{extension}");
        try
        {
            _audioRoot.AddOrUpdateFile(relative, bytes);
            var path = RootPath / relative;
            var resource = new AudioResource();
            resource.Load(IoCManager.Instance!, path);
            var specifier = new ResolvedPathSpecifier(path);
            if (source is { } entity)
                _audio.PlayEntity(resource.AudioStream, entity, specifier, parameters);
            else
                _audio.PlayGlobal(resource.AudioStream, specifier, parameters);
        }
        // The bytes come from another player's file and the audio loader throws many types on bad data; a broken
        // file must not break the client's event loop. (No OutOfMemoryException filter: the client sandbox forbids
        // that type, and launcher clients refuse to load an assembly that names it.)
        catch (Exception e)
        {
            Log.Warning($"Couldn't play admin-uploaded audio: {e.Message}");
        }
        finally
        {
            _audioRoot.RemoveFile(relative);
        }
    }
}
