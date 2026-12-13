// Ported from Misfits (https://github.com/Misfit-Sanctuary/nuclear-14) via fallout14-template (https://github.com/fallout14/fallout14-template): Content.Shared/Motd/MotdMessages.cs
using System;
using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Misfits.Motd;

/// <summary>
/// Sent by a client editing the Message of the Day from the window. The server checks the admin flag itself and ignores anything it cannot validate.
/// </summary>
public sealed class MotdEditMessage : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;

    public MotdEditAction Action;

    public string Text = string.Empty;

    public string[] Images = Array.Empty<string>();

    public string Question = string.Empty;

    public string[] Options = Array.Empty<string>();

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        Action = (MotdEditAction) buffer.ReadByte();

        Text = buffer.ReadString();

        Images = new string[buffer.ReadByte()];
        for (var i = 0; i < Images.Length; i++)
            Images[i] = buffer.ReadString();

        Question = buffer.ReadString();

        Options = new string[buffer.ReadByte()];
        for (var i = 0; i < Options.Length; i++)
            Options[i] = buffer.ReadString();
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        buffer.Write((byte) Action);
        buffer.Write(Text);

        var imageCount = Math.Min(Images.Length, MotdLimits.MaxEntries);
        buffer.Write((byte) imageCount);
        for (var i = 0; i < imageCount; i++)
            buffer.Write(Images[i]);

        buffer.Write(Question);

        var optionCount = Math.Min(Options.Length, MotdLimits.MaxEntries);
        buffer.Write((byte) optionCount);
        for (var i = 0; i < optionCount; i++)
            buffer.Write(Options[i]);
    }

    public override NetDeliveryMethod DeliveryMethod => NetDeliveryMethod.ReliableOrdered;
}
