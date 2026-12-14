using System;

namespace Chat.Client.Handlers
{
    public class SystemMessageHandler : IClientPacketHandler
    {
        private readonly Action<string, string> _onSystemMessage;

        public SystemMessageHandler(Action<string, string> onSystemMessage)
        {
            _onSystemMessage = onSystemMessage;
        }

        public bool CanHandle(string packetType) => packetType == "System";

        public void Handle(string payload)
        {
            _onSystemMessage?.Invoke("Система", payload);
        }
    }
}