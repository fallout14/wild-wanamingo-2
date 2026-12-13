using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// Reloads the roster from the database.
/// </summary>
[Serializable, NetSerializable]
public sealed class FactionRosterRefreshMessage : EuiMessageBase;
