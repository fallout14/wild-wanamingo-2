// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Client/_Misfits/ManholeSpawner/ManholeSpawnerVisualizerSystem.cs
using Content.Shared._Misfits.ManholeSpawner;
using Robust.Client.GameObjects;

namespace Content.Client._Misfits.ManholeSpawner;

public sealed partial class ManholeSpawnerVisualizerSystem : VisualizerSystem<ManholeSpawnerComponent>
{
    protected override void OnAppearanceChange(EntityUid uid, ManholeSpawnerComponent component, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (!AppearanceSystem.TryGetData(uid, ManholeSpawnerVisuals.Open, out bool open, args.Component))
            return;

        SpriteSystem.LayerSetRsiState((uid, args.Sprite), 0, open ? component.OpenState : component.ClosedState);
    }
}