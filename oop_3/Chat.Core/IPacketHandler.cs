namespace Chat.Core;

public interface IPacketHandler
{
    PacketType SupportedType { get; }
    Task HandleAsync(ChatPacket packet);
}
