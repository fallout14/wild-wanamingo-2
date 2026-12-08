using Content.Shared.StepTrigger.Systems;

namespace Content.Shared._WW.Traps;

public sealed class F14StepTriggerAnyoneSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<F14StepTriggerAnyoneComponent, StepTriggerAttemptEvent>(OnStepTriggerAttempt);
    }

    private void OnStepTriggerAttempt(Entity<F14StepTriggerAnyoneComponent> ent, ref StepTriggerAttemptEvent args)
    {
        args.Continue = true;
    }
}
