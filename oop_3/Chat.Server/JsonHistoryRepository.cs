using System.Text.Json;
using Chat.Core;

namespace Chat.Server;

public class JsonHistoryRepository : IHistoryRepository
{
    private readonly string _filePath;
    private readonly object _fileLock = new();
    private static readonly JsonSerializerOptions _options = new() { WriteIndented = true };

    public JsonHistoryRepository(string filePath = "chat_history.json")
    {
        _filePath = filePath;
    }

    public List<ChatPacket> LoadHistory()
    {
        lock (_fileLock)
        {
            if (!File.Exists(_filePath))
                return new List<ChatPacket>();

            try
            {
                var json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<List<ChatPacket>>(json, _options) ?? new List<ChatPacket>();
            }
            catch
            {
                return new List<ChatPacket>();
            }
        }
    }

    public void SaveHistory(IEnumerable<ChatPacket> messages)
    {
        lock (_fileLock)
        {
            var json = JsonSerializer.Serialize(messages.ToList(), _options);
            File.WriteAllText(_filePath, json);
        }
    }
}
