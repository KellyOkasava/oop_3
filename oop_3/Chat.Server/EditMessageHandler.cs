using Chat.Core;

namespace Chat.Server;

public class EditMessageHandler : IPacketHandler
{
    private readonly ChatRoom _chatRoom;

    public PacketType SupportedType => PacketType.EditMessage;

    public EditMessageHandler(ChatRoom chatRoom)
    {
        _chatRoom = chatRoom;
    }

    public async Task HandleAsync(ChatPacket packet)
    {
        if (string.IsNullOrWhiteSpace(packet.MessageId) || string.IsNullOrWhiteSpace(packet.Content))
            return;

        await _chatRoom.EditMessageAsync(packet.Sender, packet.MessageId, packet.Content);
    }
}
