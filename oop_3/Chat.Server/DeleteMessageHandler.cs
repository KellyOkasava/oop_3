using Chat.Core;

namespace Chat.Server;

public class DeleteMessageHandler : IPacketHandler
{
    private readonly ChatRoom _chatRoom;

    public PacketType SupportedType => PacketType.DeleteMessage;

    public DeleteMessageHandler(ChatRoom chatRoom)
    {
        _chatRoom = chatRoom;
    }

    public async Task HandleAsync(ChatPacket packet)
    {
        if (string.IsNullOrWhiteSpace(packet.MessageId))
            return;

        await _chatRoom.DeleteMessageAsync(packet.Sender, packet.MessageId);
    }
}
