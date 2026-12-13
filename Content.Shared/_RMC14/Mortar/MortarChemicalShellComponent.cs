// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/_RMC14/Mortar/MortarChemicalShellComponent.cs
using Content.Shared.Containers.ItemSlots;
using Robust.Shared.Prototypes;

namespace Content.Shared._RMC14.Mortar;

/// <summary>
/// A shell with no payload of its own that mixes two beakers and lands them in a puff.
/// </summary>
[RegisterComponent]
[Access(typeof(SharedMortarSystem))]
public sealed partial class MortarChemicalShellComponent : Component
{
    public const string BeakerSlotAId = "BeakerSlotA";
    public const string BeakerSlotBId = "BeakerSlotB";

    [DataField(required: true)]
    public ItemSlot BeakerSlotA = new();

    [DataField(required: true)]
    public ItemSlot BeakerSlotB = new();

    /// <summary>
    /// Smoke entity the mixed solution is released through.
    /// </summary>
    [DataField]
    public EntProtoId SmokePrototype = "Smoke";

    /// <summary>
    /// How long the impact puff lasts. It never spreads.
    /// </summary>
    [DataField]
    public float PuffDuration = 2f;
}
