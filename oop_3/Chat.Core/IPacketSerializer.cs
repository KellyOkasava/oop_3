namespace Chat.Core;

public interface IPacketSerializer
{
    string Serialize(ChatPacket packet);
    ChatPacket? Deserialize(string rawData);
}
