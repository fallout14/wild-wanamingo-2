// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/_Misfits/Scope/ScopeSystem.cs
// Changed for Wild Wanamingo: the reading handler lives in its own system instead of the scope system.
using Content.Server.Chat.Managers;
using Content.Shared._Misfits.Rangefinder;
using Content.Shared.Chat;
using Robust.Server.Player;

namespace Content.Server._Misfits.Rangefinder;

/// <summary>
/// Posts each laser rangefinder reading into the user's own local chat, so the coordinates stay on screen.
/// </summary>
public sealed partial class LaserRangefinderChatSystem : EntitySystem
{
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IPlayerManager _player = default!;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<LaserRangefinderComponent, RangefinderReadingEvent>(OnRangefinderReading);
    }

    private void OnRangefinderReading(Entity<LaserRangefinderComponent> ent, ref RangefinderReadingEvent args)
    {
        if (!_player.TryGetSessionByEntity(args.User, out var session))
            return;

        _chat.ChatMessageToOne(ChatChannel.Local, args.Text, args.Text, EntityUid.Invalid, false, session.Channel);
    }
}
