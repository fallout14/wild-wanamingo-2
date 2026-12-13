// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/Motd/MOTDSystem.cs
using System;
using System.Linq;
using System.Text.Json;
using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Server.GameTicking;
using Content.Shared.Administration;
using Content.Shared.CCVar;
using Content.Shared.Database;
using Content.Shared._Misfits.Motd;
using Robust.Server.Player;
using Robust.Shared.ContentPack;
using Robust.Shared.Configuration;
using Robust.Shared.Console;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Misfits.Motd;

/// <summary>
/// The outcome of a player trying to vote in the Message of the Day poll.
/// </summary>
public enum MotdVoteResult : byte
{
    /// <summary>
    /// There is no poll running.
    /// </summary>
    NoPoll,

    /// <summary>
    /// The given option does not exist in the poll.
    /// </summary>
    InvalidOption,

    /// <summary>
    /// The vote was recorded.
    /// </summary>
    Voted,

    /// <summary>
    /// The vote was recorded, replacing the option the player voted for previously.
    /// </summary>
    Changed,
}
