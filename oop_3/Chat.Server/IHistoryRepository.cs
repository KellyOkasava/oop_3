using Chat.Core;

namespace Chat.Server;

public interface IHistoryRepository
{
    List<ChatPacket> LoadHistory();
    void SaveHistory(IEnumerable<ChatPacket> messages);
}
