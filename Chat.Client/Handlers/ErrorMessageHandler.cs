using System;

namespace Chat.Client.Handlers
{
    public class ErrorMessageHandler : IClientPacketHandler
    {
        private readonly Action<string> _onErrorReceived;

        public ErrorMessageHandler(Action<string> onErrorReceived)
        {
            _onErrorReceived = onErrorReceived;
        }

        public bool CanHandle(string packetType) => packetType == "Error";

        public void Handle(string payload)
        {
            _onErrorReceived?.Invoke(payload);
        }
    }
}