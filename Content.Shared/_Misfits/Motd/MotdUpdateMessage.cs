// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/Motd/MotdMessages.cs
using System;
using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Motd;

/// <summary>
/// Sent by the server to keep the Message of the Day window on a client up to date. Contains the message, the pictures and the current state of the poll.
/// </summary>
public sealed class MotdUpdateMessage : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;

    /// <summary>
    /// Whether the client should open the window, as opposed to only refreshing it if it is already open.
    /// </summary>
    public bool Open;

    public string Text = string.Empty;

    public string[] Images = Array.Empty<string>();

    public bool HasPoll;

    public string Question = string.Empty;

    public string[] Options = Array.Empty<string>();

    /// <summary>
    /// The amount of votes for each entry of <see cref="Options"/>.
    /// </summary>
    public int[] Votes = Array.Empty<int>();

    public int TotalVotes;

    /// <summary>
    /// The 1-based option this client voted for, or 0 if it has not voted.
    /// </summary>
    public int YourVote;

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        Open = buffer.ReadBoolean();
        buffer.ReadPadBits();

        Text = buffer.ReadString();

        Images = new string[buffer.ReadByte()];
        for (var i = 0; i < Images.Length; i++)
            Images[i] = buffer.ReadString();

        HasPoll = buffer.ReadBoolean();
        buffer.ReadPadBits();

        if (!HasPoll)
            return;

        Question = buffer.ReadString();

        var count = buffer.ReadByte();
        Options = new string[count];
        Votes = new int[count];
        for (var i = 0; i < count; i++)
        {
            Options[i] = buffer.ReadString();
            Votes[i] = buffer.ReadVariableInt32();
        }

        TotalVotes = buffer.ReadVariableInt32();
        YourVote = buffer.ReadVariableInt32();
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        buffer.Write(Open);
        buffer.WritePadBits();

        buffer.Write(Text);

        var imageCount = Math.Min(Images.Length, MotdLimits.MaxEntries);
        buffer.Write((byte) imageCount);
        for (var i = 0; i < imageCount; i++)
            buffer.Write(Images[i]);

        var hasPoll = HasPoll && Options.Length > 0;
        buffer.Write(hasPoll);
        buffer.WritePadBits();

        if (!hasPoll)
            return;

        buffer.Write(Question);

        var optionCount = Math.Min(Options.Length, MotdLimits.MaxEntries);
        buffer.Write((byte) optionCount);
        for (var i = 0; i < optionCount; i++)
        {
            buffer.Write(Options[i]);
            buffer.WriteVariableInt32(i < Votes.Length ? Votes[i] : 0);
        }

        buffer.WriteVariableInt32(TotalVotes);
        buffer.WriteVariableInt32(YourVote);
    }

    public override NetDeliveryMethod DeliveryMethod => NetDeliveryMethod.ReliableOrdered;
}
