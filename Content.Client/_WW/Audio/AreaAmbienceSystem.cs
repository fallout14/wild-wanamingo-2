// WW: Plays the looping background sound for the area the local player is in, crossfading between areas.
using Content.Client.Gameplay;
using Content.Shared._WW.Audio;
using Content.Shared.CCVar;
using Content.Shared.EntityConditions;
using Content.Shared.GameTicking;
using Robust.Client.Player;
using Robust.Client.State;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._WW.Audio;

/// <summary>
/// Picks the highest-priority <see cref="AreaAmbiencePrototype"/> whose conditions pass for the local player, loops
/// it, and crossfades to the next one when the player changes area. Volume follows the Ambience slider, so these
/// loops play alongside ambient music rather than replacing it.
/// </summary>
public sealed partial class AreaAmbienceSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IStateManager _state = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedEntityConditionsSystem _conditions = default!;

    /// <summary>
    /// How often the area conditions are re-checked. Tile-percent conditions scan nearby tiles, so not every frame.
    /// </summary>
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

    /// <summary>
    /// A new area must win this many checks in a row before the loop switches, so walking along the edge of an
    /// area doesn't flip the sound back and forth.
    /// </summary>
    private const int SwitchConfirmChecks = 2;

    /// <summary>
    /// Area ambience prototypes, highest priority first.
    /// </summary>
    private readonly List<AreaAmbiencePrototype> _sortedAreas = [];

    /// <summary>
    /// Streams that are fading in or out, by audio entity.
    /// </summary>
    private readonly Dictionary<EntityUid, Fade> _fades = [];

    private readonly List<EntityUid> _finishedFades = [];

    private TimeSpan _nextCheck;

    /// <summary>
    /// The player's Ambience slider, converted to decibels.
    /// </summary>
    private float _sliderVolume;

    private AreaAmbiencePrototype? _current;
    private EntityUid? _currentStream;

    private AreaAmbiencePrototype? _pending;
    private int _pendingChecks;

    /// <summary>
    /// A linear change in gain over time, for crossfading.
    /// </summary>
    private sealed class Fade
    {
        public float FromGain;
        public float ToGain;
        public float ElapsedSeconds;
        public float DurationSeconds;
        public bool StopWhenDone;
    }

    public override void Initialize()
    {
        base.Initialize();

        Subs.CVar(_cfg, CCVars.AmbienceVolume, OnAmbienceVolumeChanged, true);
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);

        // ContentAudioSystem silences every audio entity on round restart. Drop the loop here so the next check
        // starts it again at the right volume.
        SubscribeNetworkEvent<RoundRestartCleanupEvent>(OnRoundRestartCleanup);

        RebuildSortedAreas();
    }

    public override void Shutdown()
    {
        base.Shutdown();
        StopAll(immediate: true);
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        UpdateFades(frameTime);

        // GameplayStateBase covers both normal play and mapping mode, so mappers hear areas as they build them.
        if (_state.CurrentState is not GameplayStateBase)
        {
            if (_current != null || _currentStream != null)
                StopAll(immediate: false);

            return;
        }

        var now = _timing.RealTime;
        if (now < _nextCheck)
            return;

        _nextCheck = now + CheckInterval;

        // Something outside this system removed the loop (an audio reset, for example), so start it again.
        if (_current != null && (_currentStream == null || !Exists(_currentStream.Value)))
        {
            _currentStream = null;
            StartLoop(_current);
        }

        var picked = PickArea();
        if (picked == _current)
        {
            _pending = null;
            _pendingChecks = 0;
            return;
        }

        if (picked == _pending)
        {
            _pendingChecks++;
        }
        else
        {
            _pending = picked;
            _pendingChecks = 1;
        }

        if (_pendingChecks >= SwitchConfirmChecks)
            SwitchTo(picked);
    }

    private void OnAmbienceVolumeChanged(float gain)
    {
        _sliderVolume = SharedAudioSystem.GainToVolume(gain);
        ApplyCurrentVolume();
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (!args.WasModified<AreaAmbiencePrototype>())
            return;

        RebuildSortedAreas();

        // Reloading replaces the prototype instances, so restart from the new data.
        StopAll(immediate: true);
    }

    private void OnRoundRestartCleanup(RoundRestartCleanupEvent ev)
    {
        StopAll(immediate: true);
    }

    private void RebuildSortedAreas()
    {
        _sortedAreas.Clear();
        _sortedAreas.AddRange(_proto.EnumeratePrototypes<AreaAmbiencePrototype>());
        _sortedAreas.Sort((a, b) => b.Priority.CompareTo(a.Priority));
    }

    private AreaAmbiencePrototype? PickArea()
    {
        if (_player.LocalEntity is not { } player)
            return null;

        foreach (var area in _sortedAreas)
        {
            if (_conditions.TryConditions(player, area.Conditions))
                return area;
        }

        return null;
    }

    private void SwitchTo(AreaAmbiencePrototype? area)
    {
        _pending = null;
        _pendingChecks = 0;

        // Two areas that share one loop file (sewer tunnels next to sewer pipes, say) keep it playing instead of
        // crossfading the sound into itself.
        if (area != null && _current != null && _currentStream != null && IsSameLoop(area, _current))
        {
            _current = area;
            ApplyCurrentVolume();
            return;
        }

        FadeOutCurrent(_current?.FadeSeconds ?? 0f);
        _current = area;

        if (area != null)
            StartLoop(area);
    }

    private static bool IsSameLoop(AreaAmbiencePrototype first, AreaAmbiencePrototype second)
    {
        return first.Sound is SoundPathSpecifier firstPath
            && second.Sound is SoundPathSpecifier secondPath
            && firstPath.Path == secondPath.Path;
    }

    private void StartLoop(AreaAmbiencePrototype area)
    {
        var audioParams = area.Sound.Params
            .WithLoop(true)
            .WithVolume(GetTargetVolume(area));

        var played = _audio.PlayGlobal(area.Sound, Filter.Local(), false, audioParams);
        if (played is not { } stream)
            return;

        _currentStream = stream.Entity;

        if (area.FadeSeconds <= 0f)
            return;

        _audio.SetGain(stream.Entity, 0f, stream.Component);
        _fades[stream.Entity] = new Fade
        {
            FromGain = 0f,
            ToGain = SharedAudioSystem.VolumeToGain(audioParams.Volume),
            DurationSeconds = area.FadeSeconds,
        };
    }

    private void FadeOutCurrent(float durationSeconds)
    {
        if (_currentStream is not { } stream)
            return;

        _currentStream = null;

        if (durationSeconds <= 0f || !TryComp<AudioComponent>(stream, out var audio))
        {
            _fades.Remove(stream);
            _audio.Stop(stream);
            return;
        }

        // Start from the current gain, which may be partway through a fade-in.
        _fades[stream] = new Fade
        {
            FromGain = audio.Gain,
            ToGain = 0f,
            DurationSeconds = durationSeconds,
            StopWhenDone = true,
        };
    }

    private void StopAll(bool immediate)
    {
        if (immediate)
        {
            foreach (var stream in _fades.Keys)
            {
                _audio.Stop(stream);
            }

            _fades.Clear();
            _audio.Stop(_currentStream);
            _currentStream = null;
        }
        else
        {
            FadeOutCurrent(_current?.FadeSeconds ?? 0f);
        }

        _current = null;
        _pending = null;
        _pendingChecks = 0;
    }

    private void UpdateFades(float frameTime)
    {
        if (_fades.Count == 0)
            return;

        _finishedFades.Clear();

        foreach (var (stream, fade) in _fades)
        {
            if (!TryComp<AudioComponent>(stream, out var audio))
            {
                _finishedFades.Add(stream);
                continue;
            }

            fade.ElapsedSeconds += frameTime;
            var progress = Math.Clamp(fade.ElapsedSeconds / fade.DurationSeconds, 0f, 1f);
            _audio.SetGain(stream, fade.FromGain + (fade.ToGain - fade.FromGain) * progress, audio);

            if (progress < 1f)
                continue;

            _finishedFades.Add(stream);

            if (fade.StopWhenDone)
                _audio.Stop(stream);
        }

        foreach (var stream in _finishedFades)
        {
            _fades.Remove(stream);
        }

        // Picks up a slider change made while the loop was still fading in.
        ApplyCurrentVolume();
    }

    /// <summary>
    /// Sets the current loop to its full volume, unless it is still fading.
    /// </summary>
    private void ApplyCurrentVolume()
    {
        if (_current == null || _currentStream is not { } stream || _fades.ContainsKey(stream))
            return;

        _audio.SetVolume(stream, GetTargetVolume(_current));
    }

    private float GetTargetVolume(AreaAmbiencePrototype area)
    {
        return area.Sound.Params.Volume + _sliderVolume;
    }
}
