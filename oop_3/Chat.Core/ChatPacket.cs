namespace Chat.Core;

public class ChatPacket
{
    public PacketType Type { get; set; }
    public string MessageId { get; set; } = string.Empty;
    public string Sender { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public bool IsSuccess { get; set; } = true;
    public List<string> Users { get; set; } = new();
    public List<ChatPacket> History { get; set; } = new();
}
