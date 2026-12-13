// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Rangefinder/LaserRangefinder.cs
using Content.Shared.Coordinates;
using Content.Shared.Coordinates.Helpers;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Rangefinder;

/// <summary>
///     Runs the rangefinder: aim at a spot, wait out the do-after, get the coordinates back.
/// </summary>
public sealed partial class LaserRangefinderSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<LaserRangefinderComponent, AfterInteractEvent>(OnRangefinderAfterInteract);
        SubscribeLocalEvent<LaserRangefinderComponent, LaserRangefinderDoAfterEvent>(OnRangefinderDoAfter);
        SubscribeLocalEvent<LaserRangefinderComponent, ExaminedEvent>(OnRangefinderExamined);
    }

    private void OnRangefinderAfterInteract(Entity<LaserRangefinderComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled)
            return;

        // The user is deliberately clicking somewhere they cannot reach, so CanReach is ignored.
        var coordinates = args.ClickLocation.SnapToGrid(EntityManager);
        if (!coordinates.IsValid(EntityManager))
            return;

        args.Handled = true;

        var user = args.User;
        var userCoordinates = _transform.GetMapCoordinates(user);
        var targetCoordinates = _transform.ToMapCoordinates(coordinates);
        if (targetCoordinates.MapId != userCoordinates.MapId)
            return;

        var distance = (targetCoordinates.Position - userCoordinates.Position).Length();
        if (distance > ent.Comp.Range)
        {
            _popup.PopupClient(Loc.GetString("laser-rangefinder-out-of-range", ("range", (int) ent.Comp.Range)),
                user,
                PopupType.SmallCaution);
            return;
        }

        var ev = new LaserRangefinderDoAfterEvent(GetNetCoordinates(coordinates));
        var doAfter = new DoAfterArgs(EntityManager, user, ent.Comp.TargetDelay, ev, ent.Owner)
        {
            BreakOnMove = true,
            NeedHand = true,
        };

        if (_doAfter.TryStartDoAfter(doAfter))
            _popup.PopupClient(Loc.GetString("laser-rangefinder-start"), user, PopupType.Medium);
    }

    private void OnRangefinderDoAfter(Entity<LaserRangefinderComponent> ent, ref LaserRangefinderDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;

        var coordinates = GetCoordinates(args.Coordinates);
        if (!coordinates.IsValid(EntityManager))
            return;

        var mapCoordinates = _transform.ToMapCoordinates(coordinates);
        var target = mapCoordinates.Position.Floored();

        // Measured from the rangefinder itself, so the readout matches the distance the mortar's
        // own range check will work out for the same coordinates.
        var distance = (mapCoordinates.Position - _transform.GetMapCoordinates(ent.Owner).Position).Length();

        var reading = Loc.GetString("laser-rangefinder-reading",
            ("x", target.X),
            ("y", target.Y),
            ("distance", (int) MathF.Round(distance)));

        // Shown locally by the client's predicted run; the server side of this call does nothing.
        _popup.PopupClient(reading, args.User, PopupType.Large);

        if (_net.IsClient)
            return;

        ent.Comp.LastTarget = target;
        Dirty(ent);
        _audio.PlayPvs(ent.Comp.LaserSound, ent.Owner);

        // Chat is server only, so the same line is handed to the server system that posts it.
        var ev = new RangefinderReadingEvent(args.User, reading);
        RaiseLocalEvent(ent.Owner, ref ev);
    }

    private void OnRangefinderExamined(Entity<LaserRangefinderComponent> ent, ref ExaminedEvent args)
    {
        using (args.PushGroup(nameof(LaserRangefinderComponent)))
        {
            args.PushMarkup(ent.Comp.LastTarget is { } target
                ? Loc.GetString("laser-rangefinder-examine", ("x", target.X), ("y", target.Y))
                : Loc.GetString("laser-rangefinder-no-reading"));
        }
    }
}
