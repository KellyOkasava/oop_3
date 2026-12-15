using System;

namespace Chat.Client.Handlers
{
    public class ChatMessageHandler : IClientPacketHandler
    {
        private readonly Action<string, string> _onMessageReceived;

        public ChatMessageHandler(Action<string, string> onMessageReceived)
        {
            _onMessageReceived = onMessageReceived;
        }

        public bool CanHandle(string packetType) => packetType == "Message";

        public void Handle(string payload)
        {
            var parts = payload.Split('|', 2);
            string sender = parts.Length > 1 ? parts[0] : "Участник";
            string text = parts.Length > 1 ? parts[1] : payload;

            _onMessageReceived?.Invoke(sender, text);
        }
    }
}