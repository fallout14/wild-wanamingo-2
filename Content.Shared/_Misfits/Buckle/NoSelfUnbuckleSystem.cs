// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_Misfits/Buckle/NoSelfUnbuckleSystem.cs
// #Misfits Change /Add:/ Prevent self-unbuckling from selected strap entities.
using Content.Shared.Buckle.Components;
using Content.Shared.Popups;

namespace Content.Shared._Misfits.Buckle;

/// <summary>
/// Cancels self-unbuckling from straps with <see cref="NoSelfUnbuckleComponent"/>.
/// </summary>
public sealed partial class NoSelfUnbuckleSystem : EntitySystem
{
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NoSelfUnbuckleComponent, UnstrapAttemptEvent>(OnUnstrapAttempt);
    }

    private void OnUnstrapAttempt(Entity<NoSelfUnbuckleComponent> ent, ref UnstrapAttemptEvent args)
    {
        if (args.User == null || args.User != args.Buckle.Owner)
            return;

        args.Cancelled = true;

        if (args.Popup)
        {
            _popup.PopupClient(Loc.GetString(ent.Comp.Popup), ent, args.User.Value);
        }
    }
}