using Robust.Shared.GameStates;

namespace Content.Shared._WW.Traps;

/// <summary>
/// Lets anyone who walks onto this set off its step trigger. A StepTrigger only fires when some component on the
/// entity agrees to it (Slippery, a mousetrap, a bear trap...); loose barbed wire has none of those, so without this
/// it never cut, rattled or made anyone scream.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class F14StepTriggerAnyoneComponent : Component;
