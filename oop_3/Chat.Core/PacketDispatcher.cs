namespace Chat.Core;

public class PacketDispatcher
{
    private readonly Dictionary<PacketType, IPacketHandler> _handlers = new();

    public PacketDispatcher(IEnumerable<IPacketHandler> handlers)
    {
        foreach (var handler in handlers)
        {
            _handlers[handler.SupportedType] = handler;
        }
    }

    public async Task DispatchAsync(ChatPacket packet)
    {
        ArgumentNullException.ThrowIfNull(packet);

        if (_handlers.TryGetValue(packet.Type, out var handler))
        {
            await handler.HandleAsync(packet);
        }
    }
}
