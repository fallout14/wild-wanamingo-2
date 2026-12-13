// Ported from fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/Physics/LoadMetricsSystem.cs
using System.Linq;
using System.Reflection;
using Content.Server.NPC.HTN;
using Content.Shared.NPC;
using Prometheus;
using Robust.Server.DataMetrics;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Dynamics.Contacts;
using Robust.Shared.Physics.Systems;

namespace Content.Server._Misfits.Physics;

/// <summary>
/// Publishes what keeps the server busy to Prometheus/Grafana: awake physics bodies, awake AI mobs and physics
/// contacts, each broken down by the most common entity prototypes. Physics only costs time for bodies that are
/// moving or not yet asleep, and mobs only while awake, so these show what is eating the tick.
/// </summary>
/// <remarks>
/// Runs only when Prometheus scrapes (about every 15 seconds), not every tick, so LINQ is fine here.
/// </remarks>
public sealed partial class LoadMetricsSystem : EntitySystem
{
    [Dependency] private IMetricsManager _metrics = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;

    /// <summary>
    /// How many prototypes to list by name; the rest only count toward the totals.
    /// </summary>
    private const int TopKinds = 15;

    private static readonly Gauge AwakeBodies = Metrics.CreateGauge(
        "ss14_physics_awake_bodies",
        "Physics objects that are moving or haven't gone to sleep yet.");

    private static readonly Gauge AwakeBodiesByKind = Metrics.CreateGauge(
        "ss14_physics_awake_bodies_by_kind",
        "Awake physics objects for the most common kinds of thing.",
        "kind");

    private static readonly Gauge NpcCount = Metrics.CreateGauge(
        "ss14_npc_count",
        "Mobs run by the AI, split into awake and asleep.",
        "state");

    private static readonly Gauge AwakeNpcsByKind = Metrics.CreateGauge(
        "ss14_npc_awake_by_kind",
        "Awake AI mobs for the most common kinds of mob.",
        "kind");

    private static readonly Gauge Contacts = Metrics.CreateGauge(
        "ss14_physics_contacts",
        "Physics contacts the engine walks every step. busy = at least one side is moving, idle = both asleep or static.",
        "state");

    private static readonly Gauge ContactsByKind = Metrics.CreateGauge(
        "ss14_physics_contacts_by_kind",
        "Which kinds of thing show up in the most physics contacts.",
        "kind");

    /// <summary>
    /// The engine keeps its contact list private, so it is read by reflection for these numbers only. If the
    /// engine renames the field this becomes null and the contact metrics stop updating.
    /// </summary>
    private static readonly FieldInfo? ActiveContactsField =
        typeof(SharedPhysicsSystem).GetField("_activeContacts", BindingFlags.Instance | BindingFlags.NonPublic);

    // Labels published last time, so ones that drop out of the top list get removed.
    private readonly HashSet<string> _shownBodyKinds = [];
    private readonly HashSet<string> _shownNpcKinds = [];
    private readonly HashSet<string> _shownContactKinds = [];
    private readonly Dictionary<string, int> _tally = [];

    public override void Initialize()
    {
        base.Initialize();
        _metrics.UpdateMetrics += UpdateLoadMetrics;
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _metrics.UpdateMetrics -= UpdateLoadMetrics;
    }

    private void UpdateLoadMetrics()
    {
        _tally.Clear();
        foreach (var body in _physics.AwakeBodies)
        {
            Bump(GetKind(body.Owner));
        }

        AwakeBodies.Set(_physics.AwakeBodies.Count);
        Publish(AwakeBodiesByKind, _shownBodyKinds);

        var total = 0;
        var htnQuery = EntityQueryEnumerator<HTNComponent>();
        while (htnQuery.MoveNext(out _, out _))
        {
            total++;
        }

        // Awake AI mobs carry ActiveNPCComponent.
        _tally.Clear();
        var awake = 0;
        var activeQuery = EntityQueryEnumerator<ActiveNPCComponent>();
        while (activeQuery.MoveNext(out var uid, out _))
        {
            awake++;
            Bump(GetKind(uid));
        }

        NpcCount.WithLabels("awake").Set(awake);
        NpcCount.WithLabels("asleep").Set(Math.Max(0, total - awake));
        Publish(AwakeNpcsByKind, _shownNpcKinds);

        UpdateContactMetrics();
    }

    private void UpdateContactMetrics()
    {
        if (ActiveContactsField?.GetValue(_physics) is not LinkedList<Contact> contacts)
            return;

        var busy = 0;
        var idle = 0;
        var touching = 0;
        _tally.Clear();

        foreach (var contact in contacts)
        {
            if (contact.IsTouching)
                touching++;

            var aActive = contact.BodyA is { Awake: true } a && a.BodyType != BodyType.Static;
            var bActive = contact.BodyB is { Awake: true } b && b.BodyType != BodyType.Static;
            if (aActive || bActive)
                busy++;
            else
                idle++;

            Bump(GetKind(contact.EntityA));
            Bump(GetKind(contact.EntityB));
        }

        Contacts.WithLabels("busy").Set(busy);
        Contacts.WithLabels("idle").Set(idle);
        Contacts.WithLabels("touching").Set(touching);
        Publish(ContactsByKind, _shownContactKinds);
    }

    private string GetKind(EntityUid uid)
    {
        if (!Exists(uid))
            return "(deleted)";

        return MetaData(uid).EntityPrototype?.ID ?? "(no prototype)";
    }

    private void Bump(string kind)
    {
        _tally[kind] = _tally.GetValueOrDefault(kind) + 1;
    }

    /// <summary>
    /// Puts the largest few kinds on the graph and removes any that are no longer in the top list.
    /// </summary>
    private void Publish(Gauge gauge, HashSet<string> shown)
    {
        var top = _tally.OrderByDescending(pair => pair.Value).Take(TopKinds).ToList();

        foreach (var old in shown)
        {
            if (top.All(pair => pair.Key != old))
                gauge.RemoveLabelled(old);
        }

        shown.Clear();
        foreach (var (kind, count) in top)
        {
            gauge.WithLabels(kind).Set(count);
            shown.Add(kind);
        }
    }
}
