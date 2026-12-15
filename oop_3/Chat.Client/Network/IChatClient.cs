using System;
using System.Threading.Tasks;

namespace Chat.Client.Network
{
    public interface IChatClient : IDisposable
    {
        bool IsConnected { get; }
        event Action<string>? RawMessageReceived;
        event Action<string>? Disconnected;

        Task ConnectAsync(string ip, int port, string username);
        Task SendMessageAsync(string text);
        Task EditMessageAsync(string messageId, string newText);
        Task DeleteMessageAsync(string messageId);
        Task DisconnectAsync();
    }
}