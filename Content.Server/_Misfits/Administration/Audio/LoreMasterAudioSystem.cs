// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Administration/LoreMasterAudioSystem.cs
// Changed for Wild Wanamingo: results are locale IDs, and local uploads report back too.
using System.IO;
using Content.Server.Administration.Managers;
using Content.Shared._Misfits.Administration.Audio;
using Content.Shared.Administration;
using Robust.Server.Player;
using Robust.Shared.Player;

namespace Content.Server._Misfits.Administration.Audio;

/// <summary>
/// Plays audio files that admins upload: either around the admin's entity (for event characters) or for every
/// player. Needs the Fun admin flag. MP3s are decoded to WAV here because clients can't decode them.
/// </summary>
public sealed partial class LoreMasterAudioSystem : EntitySystem
{
    [Dependency] private IAdminManager _admins = default!;
    [Dependency] private IPlayerManager _players = default!;

    /// <summary>
    /// Decibels for globally played uploads, quieter than full volume so they don't drown out the game.
    /// </summary>
    private const float GlobalVolume = -8f;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<UploadLoreMasterAudioEvent>(OnUploadLocalAudio);
        SubscribeNetworkEvent<UploadGlobalAdminAudioEvent>(OnUploadGlobalAudio);
    }

    private void OnUploadLocalAudio(UploadLoreMasterAudioEvent upload, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        if (!_admins.HasAdminFlag(session, AdminFlags.Fun))
        {
            SendResult(session, false, "f14-admin-audio-no-permission");
            return;
        }

        if (session.AttachedEntity is not { Valid: true } source)
        {
            SendResult(session, false, "f14-admin-audio-no-entity");
            return;
        }

        if (!TryPrepareAudio(upload.Data, upload.Extension, out var data, out var extension, out var error))
        {
            SendResult(session, false, error);
            return;
        }

        RaiseNetworkEvent(new PlayLoreMasterAudioEvent(data, extension, GetNetEntity(source)),
            Filter.Empty().AddPlayersByPvs(source));
        SendResult(session, true, "f14-admin-audio-local-playing");
    }

    private void OnUploadGlobalAudio(UploadGlobalAdminAudioEvent upload, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        if (!_admins.HasAdminFlag(session, AdminFlags.Fun))
        {
            SendResult(session, false, "f14-admin-audio-no-permission");
            return;
        }

        if (!TryPrepareAudio(upload.Data, upload.Extension, out var data, out var extension, out var error))
        {
            SendResult(session, false, error);
            return;
        }

        RaiseNetworkEvent(new PlayUploadedGlobalAdminAudioEvent(data, extension, GlobalVolume),
            Filter.Empty().AddAllPlayers(_players));
        SendResult(session, true, "f14-admin-audio-global-playing");
    }

    private void SendResult(ICommonSession session, bool success, string message)
    {
        RaiseNetworkEvent(new AdminAudioUploadResultEvent(success, message), Filter.SinglePlayer(session));
    }

    /// <summary>
    /// Checks the upload and converts MP3 to WAV.
    /// </summary>
    /// <param name="error">Locale ID explaining the failure.</param>
    private static bool TryPrepareAudio(byte[] input,
        string claimedExtension,
        out byte[] data,
        out string extension,
        out string error)
    {
        data = input;
        extension = claimedExtension;
        error = string.Empty;

        if (!AdminAudioFormat.TryGetExtension(input, out var actualExtension) || actualExtension != claimedExtension)
        {
            error = "f14-admin-audio-invalid";
            return false;
        }

        if (claimedExtension != AdminAudioFormat.Mp3)
            return true;

        try
        {
            data = AdminMp3Converter.DecodeToWav(input);
            extension = AdminAudioFormat.Wav;
            return true;
        }
        // NLayer reports damaged files with a mix of exception types; all of them mean "not a usable MP3".
        catch (Exception e) when (e is InvalidDataException
                                      or IOException
                                      or ArgumentException
                                      or IndexOutOfRangeException
                                      or NotSupportedException)
        {
            error = "f14-admin-audio-mp3-failed";
            return false;
        }
    }
}
