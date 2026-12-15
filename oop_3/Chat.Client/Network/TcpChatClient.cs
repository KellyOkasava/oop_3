using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Chat.Core;

namespace Chat.Client.Network
{
    public class TcpChatClient : IChatClient
    {
        private readonly IPacketSerializer _serializer;
        private TcpClient? _tcpClient;
        private StreamReader? _reader;
        private StreamWriter? _writer;
        private CancellationTokenSource? _cts;
        private string _username = string.Empty;

        public bool IsConnected => _tcpClient?.Connected ?? false;

        public event Action<string>? RawMessageReceived;
        public event Action<string>? Disconnected;

        public TcpChatClient() : this(new JsonPacketSerializer())
        {
        }

        public TcpChatClient(IPacketSerializer serializer)
        {
            _serializer = serializer;
        }

        public async Task ConnectAsync(string ip, int port, string username)
        {
            if (IsConnected) return;

            _username = username;
            _tcpClient = new TcpClient();
            _cts = new CancellationTokenSource();

            try
            {
                await _tcpClient.ConnectAsync(ip, port);

                var stream = _tcpClient.GetStream();
                _reader = new StreamReader(stream, Encoding.UTF8);
                _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

                var loginPacket = new ChatPacket
                {
                    Type = PacketType.Login,
                    Sender = username
                };
                await _writer.WriteLineAsync(_serializer.Serialize(loginPacket));

                _ = ListenServerAsync(_cts.Token);
            }
            catch (Exception ex)
            {
                Cleanup();
                throw new Exception($"Не удалось подключиться: {ex.Message}");
            }
        }

        private async Task ListenServerAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && _reader != null)
                {
                    string? line = await _reader.ReadLineAsync(token);

                    if (line == null)
                    {
                        Disconnected?.Invoke("Сервер разорвал соединение.");
                        break;
                    }

                    RawMessageReceived?.Invoke(line);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Disconnected?.Invoke($"Ошибка сети: {ex.Message}");
            }
            finally
            {
                Cleanup();
            }
        }

        public async Task SendMessageAsync(string text)
        {
            if (!IsConnected || _writer == null) return;

            try
            {
                var msgPacket = new ChatPacket
                {
                    Type = PacketType.ChatMessage,
                    Sender = _username,
                    Content = text
                };
                await _writer.WriteLineAsync(_serializer.Serialize(msgPacket));
            }
            catch (Exception ex)
            {
                Disconnected?.Invoke($"Ошибка отправки: {ex.Message}");
                Cleanup();
            }
        }

        public async Task EditMessageAsync(string messageId, string newText)
        {
            if (!IsConnected || _writer == null) return;

            try
            {
                var packet = new ChatPacket
                {
                    Type = PacketType.EditMessage,
                    MessageId = messageId,
                    Sender = _username,
                    Content = newText
                };
                await _writer.WriteLineAsync(_serializer.Serialize(packet));
            }
            catch (Exception ex)
            {
                Disconnected?.Invoke($"Ошибка отправки: {ex.Message}");
                Cleanup();
            }
        }

        public async Task DeleteMessageAsync(string messageId)
        {
            if (!IsConnected || _writer == null) return;

            try
            {
                var packet = new ChatPacket
                {
                    Type = PacketType.DeleteMessage,
                    MessageId = messageId,
                    Sender = _username
                };
                await _writer.WriteLineAsync(_serializer.Serialize(packet));
            }
            catch (Exception ex)
            {
                Disconnected?.Invoke($"Ошибка отправки: {ex.Message}");
                Cleanup();
            }
        }

        public Task DisconnectAsync()
        {
            Cleanup();
            return Task.CompletedTask;
        }

        private void Cleanup()
        {
            _cts?.Cancel();
            _reader?.Dispose();
            _writer?.Dispose();
            _tcpClient?.Close();
            _tcpClient = null;
        }

        public void Dispose() => Cleanup();
    }
}
