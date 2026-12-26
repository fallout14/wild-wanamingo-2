// WW: rank picker, rebuilt from fallout14-template (https://github.com/fallout14/fallout14-template):
// Content.Client/_Misfits/FactionRank/FactionRankPreferenceSystem.cs (BuildPicker).
using Content.Shared._Misfits.NCRRankPin;
using Content.Shared._Misfits.RankTitle;
using Content.Shared.Roles;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._WW.Roles;

/// <summary>
/// The dropdown next to an NCR job that chooses which unlocked rank a character wears. Locked ranks are listed greyed
/// out with the hours they need. Hidden until the server says what is unlocked.
/// </summary>
public sealed class FactionRankPicker : OptionButton
{
    private readonly FactionRankPickSystem _picks;
    private readonly IPrototypeManager _prototypes;
    private readonly IComponentFactory _components;
    private readonly NCRRankPinProgressionPrototype _progression;
    private readonly int _slot;

    private FactionRankPicker(
        FactionRankPickSystem picks,
        IPrototypeManager prototypes,
        IComponentFactory components,
        NCRRankPinProgressionPrototype progression,
        int slot)
    {
        _picks = picks;
        _prototypes = prototypes;
        _components = components;
        _progression = progression;
        _slot = slot;

        MinWidth = 165;
        VerticalAlignment = VAlignment.Center;
        Margin = new Thickness(3f, 3f, 0f, 0f);
        ToolTip = Loc.GetString("faction-rank-picker-tooltip");
        OnItemSelected += args =>
        {
            SelectId(args.Id);
            _picks.SetPick(_slot, _progression, _progression.Thresholds[args.Id].Entity);
        };
    }

    /// <summary>
    /// A dropdown for this job and character slot, or null when the job has no rank pins or no character is loaded.
    /// </summary>
    public static FactionRankPicker? Create(int? slot, ProtoId<JobPrototype> job, IPrototypeManager prototypes)
    {
        var entMan = IoCManager.Resolve<IEntityManager>();
        var picks = entMan.System<FactionRankPickSystem>();
        if (slot is not { } s || picks.GetProgression(job) is not { } progression)
            return null;

        return new FactionRankPicker(picks, prototypes, entMan.ComponentFactory, progression, s);
    }

    /// <inheritdoc/>
    protected override void EnteredTree()
    {
        base.EnteredTree();
        _picks.OptionsUpdated += OnOptionsUpdated;
        Refresh();
    }

    /// <inheritdoc/>
    protected override void ExitedTree()
    {
        base.ExitedTree();
        _picks.OptionsUpdated -= OnOptionsUpdated;
    }

    private void OnOptionsUpdated(int slot)
    {
        if (slot == _slot)
            Refresh();
    }

    private void Refresh()
    {
        Clear();
        var standing = _picks.GetStanding(_slot, _progression);
        Visible = standing is { Held: >= 0 };
        if (standing == null)
            return;

        for (var i = 0; i < _progression.Thresholds.Count; i++)
        {
            var threshold = _progression.Thresholds[i];
            var name = RankName(threshold.Entity);
            if (i > standing.Highest)
            {
                // Hours already served but still locked means leadership is holding them back.
                name = i <= standing.Earned
                    ? Loc.GetString("faction-rank-picker-capped", ("rank", name))
                    : Loc.GetString("faction-rank-picker-locked", ("rank", name), ("hours", threshold.Min / 3600));
            }

            AddItem(name, i);
            SetItemDisabled(i, i > standing.Highest);
        }

        if (standing.Held >= 0)
            SelectId(standing.Held);
    }

    private string RankName(EntProtoId pin)
    {
        return _prototypes.TryIndex(pin, out var proto)
            && proto.TryGetComponent<RankTitleComponent>(out var title, _components)
                ? title.RankTitle
                : pin.Id;
    }
}
