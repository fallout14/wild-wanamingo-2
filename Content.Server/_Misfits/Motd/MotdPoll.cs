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
/// A single-choice poll displayed in the Message of the Day window. The question, its options and every vote are also stored on disk, so a poll outlives a server restart.
/// </summary>
public sealed class MotdPoll
{
    public const int MaxOptions = 10;

    private readonly Dictionary<NetUserId, int> _votes = new();

    public MotdPoll(string question, IReadOnlyList<string> options, IReadOnlyDictionary<NetUserId, int>? votes = null)
    {
        Question = question;
        Options = options;

        if (votes == null)
            return;

        foreach (var (voter, option) in votes)
            _votes[voter] = option;
    }

    public string Question { get; }

    public IReadOnlyList<string> Options { get; }

    public IReadOnlyDictionary<NetUserId, int> Votes => _votes;

    public int TotalVotes => _votes.Count;

    /// <summary>
    /// Counts the votes for every option in a single pass, since the whole window is filled at once.
    /// </summary>
    public int[] GetTallies()
    {
        var tallies = new int[Options.Count];
        foreach (var option in _votes.Values)
        {
            if (option >= 1 && option <= tallies.Length)
                tallies[option - 1]++;
        }

        return tallies;
    }

    public int? GetVote(NetUserId voter)
    {
        return _votes.TryGetValue(voter, out var option) ? option : null;
    }

    public void RecordVote(NetUserId voter, int option)
    {
        _votes[voter] = option;
    }
}
