using System.Net.Sockets;
using System.Text;
using Chat.Core;

namespace Chat.Server;

public class ClientSession : IDisposable
{
    private readonly TcpClient _tcpClient;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly IPacketSerializer _serializer;
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public string UserName { get; set; } = string.Empty;
    public bool IsConnected => _tcpClient.Connected;

    public ClientSession(TcpClient tcpClient, IPacketSerializer serializer)
    {
        _tcpClient = tcpClient;
        _serializer = serializer;

        var stream = _tcpClient.GetStream();
        _reader = new StreamReader(stream, Encoding.UTF8);
        _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
    }

    public async Task<ChatPacket?> ReceivePacketAsync()
    {
        try
        {
            var line = await _reader.ReadLineAsync();
            if (line == null) return null;

            return _serializer.Deserialize(line);
        }
        catch (IOException)
        {
            return null;
        }
    }

    public async Task SendPacketAsync(ChatPacket packet)
    {
        await _sendLock.WaitAsync();
        try
        {
            if (!_tcpClient.Connected) return;
            var json = _serializer.Serialize(packet);
            await _writer.WriteLineAsync(json);
        }
        catch (Exception)
        {
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public void Dispose()
    {
        _sendLock.Dispose();
        _reader.Dispose();
        _writer.Dispose();
        _tcpClient.Dispose();
    }
}
