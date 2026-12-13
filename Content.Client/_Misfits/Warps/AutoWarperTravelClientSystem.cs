// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Client/_Misfits/Warps/AutoWarperTravelClientSystem.cs
using System;
using System.Numerics;
using Content.Client.Resources;
using Content.Shared._Misfits.Warps;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Shared.Enums;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.Client._Misfits.Warps;

/// <summary>
/// Shows the travel fade and the arrival toast for auto-warpers.
/// </summary>
public sealed partial class AutoWarperTravelClientSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IResourceCache _resources = default!;
    [Dependency] private IGameTiming _timing = default!;
    private AutoWarperTravelOverlay? _overlay;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<AutoWarperTravelEvent>(OnTravel);
        SubscribeNetworkEvent<AutoWarperArrivalEvent>(OnArrival);
    }

    /// <inheritdoc/>
    public override void Shutdown()
    {
        base.Shutdown();
        if (_overlay != null)
            _overlays.RemoveOverlay(_overlay);
    }

    private void OnTravel(AutoWarperTravelEvent args)
    {
        EnsureOverlay();

        _overlay!.StartedAt = _timing.CurTime;
        _overlay.EndsAt = _timing.CurTime + TimeSpan.FromSeconds(args.DurationSeconds);
    }

    private void OnArrival(AutoWarperArrivalEvent args)
    {
        EnsureOverlay();
        _overlay!.WelcomeText = Loc.GetString("auto-warper-welcome", ("place", args.PlaceName));
        // The travel overlay is still fading out when the server completes the move.
        _overlay.WelcomeStartedAt = _timing.CurTime + TimeSpan.FromSeconds(0.25);
        _overlay.WelcomeEndsAt = _overlay.WelcomeStartedAt + TimeSpan.FromSeconds(4);
    }

    private void EnsureOverlay()
    {
        if (_overlay != null)
            return;

        _overlay = new AutoWarperTravelOverlay(_resources, _timing);
        _overlays.AddOverlay(_overlay);
    }
}
