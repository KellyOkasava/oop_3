using System.Net;
using System.Net.Sockets;
using Chat.Core;

namespace Chat.Server;

public class TcpChatServer
{
    private readonly TcpListener _listener;
    private readonly ChatRoom _chatRoom;
    private readonly IPacketSerializer _serializer;
    private readonly PacketDispatcher _dispatcher;

    public TcpChatServer(int port, IPacketSerializer serializer, IHistoryRepository historyRepository)
    {
        _listener = new TcpListener(IPAddress.Any, port);
        _serializer = serializer;
        _chatRoom = new ChatRoom(historyRepository);

        var handlers = new List<IPacketHandler>
        {
            new ChatMessageHandler(_chatRoom),
            new EditMessageHandler(_chatRoom),
            new DeleteMessageHandler(_chatRoom)
        };
        _dispatcher = new PacketDispatcher(handlers);
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _listener.Start();
        Console.WriteLine($"Сервер запущен на порту {((IPEndPoint)_listener.LocalEndpoint).Port}. Ожидание подключений...");

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var tcpClient = await _listener.AcceptTcpClientAsync(cancellationToken);
                _ = HandleClientAsync(tcpClient);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            _listener.Stop();
        }
    }

    private async Task HandleClientAsync(TcpClient tcpClient)
    {
        using var session = new ClientSession(tcpClient, _serializer);

        try
        {
            var loginPacket = await session.ReceivePacketAsync();
            if (loginPacket == null || loginPacket.Type != PacketType.Login)
            {
                return;
            }

            bool isRegistered = await _chatRoom.TryRegisterClientAsync(session, loginPacket.Sender);
            if (!isRegistered)
            {
                return;
            }

            while (session.IsConnected)
            {
                var packet = await session.ReceivePacketAsync();
                if (packet == null) break;

                packet.Sender = session.UserName;
                await _dispatcher.DispatchAsync(packet);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[!] Ошибка в сессии {session.UserName}: {ex.Message}");
        }
        finally
        {
            await _chatRoom.RemoveClientAsync(session);
        }
    }
}
