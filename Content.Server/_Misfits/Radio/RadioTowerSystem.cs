// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Radio/RadioTowerSystem.cs
using Content.Shared._Misfits.Radio;
using Content.Shared.Popups;
using Content.Shared.Verbs;

namespace Content.Server._Misfits.Radio;

/// <summary>
/// Lets players switch map-placed radio towers on or off for the round.
/// </summary>
public sealed partial class RadioTowerSystem : EntitySystem
{
    [Dependency] private SharedPopupSystem _popup = default!;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RadioTowerComponent, GetVerbsEvent<AlternativeVerb>>(OnGetVerbs);
    }

    private void OnGetVerbs(Entity<RadioTowerComponent> tower, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        var user = args.User;
        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString(tower.Comp.Activated
                ? "radio-tower-deactivate-verb"
                : "radio-tower-activate-verb"),
            Act = () => SetActivated(tower, !tower.Comp.Activated, user),
        });
    }

    private void SetActivated(Entity<RadioTowerComponent> tower, bool activated, EntityUid user)
    {
        if (tower.Comp.Activated == activated || TerminatingOrDeleted(tower))
            return;

        tower.Comp.Activated = activated;
        _popup.PopupEntity(Loc.GetString(activated ? "radio-tower-activated" : "radio-tower-deactivated"),
            tower, user);
    }
}
