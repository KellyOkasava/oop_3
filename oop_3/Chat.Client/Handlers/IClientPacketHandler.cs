namespace Chat.Client.Handlers
{
    public interface IClientPacketHandler
    {
        bool CanHandle(string packetType);
        void Handle(string payload);
    }
}