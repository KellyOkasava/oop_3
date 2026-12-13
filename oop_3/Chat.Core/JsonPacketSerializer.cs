using System.Text.Json;

namespace Chat.Core;

public class JsonPacketSerializer : IPacketSerializer
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public string Serialize(ChatPacket packet)
    {
        ArgumentNullException.ThrowIfNull(packet);
        return JsonSerializer.Serialize(packet, _options);
    }

    public ChatPacket? Deserialize(string rawData)
    {
        if (string.IsNullOrWhiteSpace(rawData))
            return null;

        try
        {
            return JsonSerializer.Deserialize<ChatPacket>(rawData, _options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
