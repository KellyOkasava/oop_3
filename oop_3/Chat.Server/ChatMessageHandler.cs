using Chat.Core;

namespace Chat.Server;

public class ChatMessageHandler : IPacketHandler
{
    private readonly ChatRoom _chatRoom;

    public PacketType SupportedType => PacketType.ChatMessage;

    public ChatMessageHandler(ChatRoom chatRoom)
    {
        _chatRoom = chatRoom;
    }

    public async Task HandleAsync(ChatPacket packet)
    {
        if (string.IsNullOrWhiteSpace(packet.Content))
            return;

        await _chatRoom.BroadcastMessageAsync(packet.Sender, packet.Content);
    }
}
