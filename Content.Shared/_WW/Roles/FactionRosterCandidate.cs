using Robust.Shared.Serialization;

namespace Content.Shared._WW.Roles;

/// <summary>
/// A nearby player the viewer may recruit onto the roster's lowest rank.
/// </summary>
[Serializable, NetSerializable]
public sealed record FactionRosterCandidate(NetEntity Entity, string Name);
