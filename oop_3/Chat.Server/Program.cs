using System.Text;
using Chat.Core;
using Chat.Server;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

Console.Write("Введите порт для запуска сервера (Enter для 8888): ");
var input = Console.ReadLine();
int port = int.TryParse(input, out var parsedPort) && parsedPort > 0 && parsedPort <= 65535
    ? parsedPort
    : 8888;

IPacketSerializer serializer = new JsonPacketSerializer();
IHistoryRepository historyRepository = new JsonHistoryRepository();
var server = new TcpChatServer(port, serializer, historyRepository);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    Console.WriteLine("\nОстановка сервера...");
    cts.Cancel();
};

await server.StartAsync(cts.Token);
