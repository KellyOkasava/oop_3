using System.Collections.Concurrent;
using Chat.Core;

namespace Chat.Server;

public class ChatRoom
{
    private readonly ConcurrentDictionary<string, ClientSession> _clients = new(StringComparer.OrdinalIgnoreCase);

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
            Sender = sender,
            Content = content,
            Timestamp = DateTime.Now
        };

        Console.WriteLine($"[{packet.Timestamp:HH:mm:ss}] {sender}: {content}");
        await BroadcastPacketAsync(packet);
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
