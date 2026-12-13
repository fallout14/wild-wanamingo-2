// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/WaterPlant/WaterPlantSystem.cs
// Changed for Wild Wanamingo: the water plant map marker and its admin command are left out until map pins land.
using Content.Server.Power.EntitySystems;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Server.Power.Components;
using Robust.Shared.Timing;

namespace Content.Server._Misfits.WaterPlant;

/// <summary>
/// Clean water is meant to be hard to come by in the wastes: each working treatment machine slowly fills its tank,
/// but only while powered. Cut the power or wreck the machine and the water stops.
/// </summary>
public sealed partial class WaterPurifierSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private PowerReceiverSystem _power = default!;
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WaterPurifierComponent, ExaminedEvent>(OnExamined);
    }

    /// <inheritdoc/>
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<WaterPurifierComponent, ApcPowerReceiverComponent>();
        while (query.MoveNext(out var uid, out var purifier, out var receiver))
        {
            if (now < purifier.NextUpdate)
                continue;

            purifier.NextUpdate = now + purifier.Interval;
            if (!_power.IsPowered(uid, receiver)
                || !_solutions.ResolveSolution(uid, purifier.Solution, ref purifier.SolutionRef, out var solution))
            {
                continue;
            }

            var amount = FixedPoint2.Min(solution.AvailableVolume, purifier.Amount);
            if (amount > FixedPoint2.Zero)
                _solutions.TryAddReagent(purifier.SolutionRef.Value, purifier.Reagent, amount);
        }
    }

    private void OnExamined(Entity<WaterPurifierComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        args.PushMarkup(Loc.GetString(_power.IsPowered(ent.Owner)
            ? "water-purifier-examine-running"
            : "water-purifier-examine-unpowered"));
    }
}
