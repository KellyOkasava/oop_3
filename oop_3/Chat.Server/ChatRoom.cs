using System.Collections.Concurrent;
using Chat.Core;

namespace Chat.Server;

public class ChatRoom
{
    private readonly ConcurrentDictionary<string, ClientSession> _clients = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ChatPacket> _history;
    private readonly IHistoryRepository _historyRepository;
    private readonly object _historyLock = new();

    public ChatRoom(IHistoryRepository historyRepository)
    {
        _historyRepository = historyRepository;
        _history = _historyRepository.LoadHistory();
    }

    public async Task<bool> TryRegisterClientAsync(ClientSession session, string? requestedName)
    {
        var cleanName = requestedName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(cleanName))
        {
            await session.SendPacketAsync(new ChatPacket
            {
                Type = PacketType.LoginResponse,
                IsSuccess = false,
                Content = "Имя пользователя не может быть пустым."
            });
            return false;
        }

        if (!_clients.TryAdd(cleanName, session))
        {
            await session.SendPacketAsync(new ChatPacket
            {
                Type = PacketType.LoginResponse,
                IsSuccess = false,
                Content = $"Имя «{cleanName}» уже занято. Выберите другое."
            });
            return false;
        }

        session.UserName = cleanName;

        await session.SendPacketAsync(new ChatPacket
        {
            Type = PacketType.LoginResponse,
            IsSuccess = true,
            Content = "Добро пожаловать в чат!"
        });

        List<ChatPacket> historySnapshot;
        lock (_historyLock)
        {
            historySnapshot = _history.ToList();
        }

        if (historySnapshot.Count > 0)
        {
            await session.SendPacketAsync(new ChatPacket
            {
                Type = PacketType.ChatHistory,
                History = historySnapshot
            });
        }

        Console.WriteLine($"[+] Подключился: {cleanName} (Онлайн: {_clients.Count})");

        await BroadcastSystemMessageAsync($"Пользователь {cleanName} присоединился к чату.");
        await BroadcastUserListAsync();

        return true;
    }

    public async Task RemoveClientAsync(ClientSession session)
    {
        if (string.IsNullOrEmpty(session.UserName)) return;

        if (_clients.TryRemove(session.UserName, out _))
        {
            Console.WriteLine($"[-] Отключился: {session.UserName} (Онлайн: {_clients.Count})");
            await BroadcastSystemMessageAsync($"Пользователь {session.UserName} покинул чат.");
            await BroadcastUserListAsync();
        }
    }

    public async Task BroadcastMessageAsync(string sender, string content)
    {
        var packet = new ChatPacket
        {
            Type = PacketType.ChatMessage,
            MessageId = Guid.NewGuid().ToString(),
            Sender = sender,
            Content = content,
            Timestamp = DateTime.Now
        };

        lock (_historyLock)
        {
            _history.Add(packet);
            _historyRepository.SaveHistory(_history);
        }

        Console.WriteLine($"[{packet.Timestamp:HH:mm:ss}] {sender}: {content}");
        await BroadcastPacketAsync(packet);
    }

    public async Task EditMessageAsync(string sender, string messageId, string newContent)
    {
        ChatPacket? target;
        lock (_historyLock)
        {
            target = _history.FirstOrDefault(m => m.MessageId == messageId && m.Sender == sender);
            if (target == null) return;

            target.Content = $"{newContent.Trim()} (ред.)";
            _historyRepository.SaveHistory(_history);
        }

        Console.WriteLine($"[*] {sender} изменил сообщение {messageId}");

        await BroadcastPacketAsync(new ChatPacket
        {
            Type = PacketType.EditMessage,
            MessageId = messageId,
            Sender = sender,
            Content = target.Content
        });
    }

    public async Task DeleteMessageAsync(string sender, string messageId)
    {
        lock (_historyLock)
        {
            var target = _history.FirstOrDefault(m => m.MessageId == messageId && m.Sender == sender);
            if (target == null) return;

            _history.Remove(target);
            _historyRepository.SaveHistory(_history);
        }

        Console.WriteLine($"[x] {sender} удалил сообщение {messageId}");

        await BroadcastPacketAsync(new ChatPacket
        {
            Type = PacketType.DeleteMessage,
            MessageId = messageId,
            Sender = sender
        });
    }

    private async Task BroadcastSystemMessageAsync(string text)
    {
        var packet = new ChatPacket
        {
            Type = PacketType.SystemMessage,
            Sender = "Сервер",
            Content = text,
            Timestamp = DateTime.Now
        };

        await BroadcastPacketAsync(packet);
    }

    private async Task BroadcastUserListAsync()
    {
        var users = _clients.Keys.OrderBy(name => name).ToList();
        var packet = new ChatPacket
        {
            Type = PacketType.UserListUpdate,
            Users = users,
            Timestamp = DateTime.Now
        };

        await BroadcastPacketAsync(packet);
    }

    private async Task BroadcastPacketAsync(ChatPacket packet)
    {
        var tasks = _clients.Values.Select(client => client.SendPacketAsync(packet));
        await Task.WhenAll(tasks);
    }
}
