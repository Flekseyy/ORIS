namespace MyHttpServer.Framework.HttpServer;

public sealed class ConsoleManager
{
    private readonly HttpServer _server;

    public ConsoleManager(HttpServer server)
    {
        ArgumentNullException.ThrowIfNull(server);
        _server = server;
    }

    public void Run()
    {
        var isRunning = true;
        ShowMenu();
        while (isRunning)
        {

            var input = Console.ReadLine()?.Trim().ToLowerInvariant();

            if (string.IsNullOrEmpty(input))
                continue;

            var command = input.Split(' ', 2)[0];

            switch (command)
            {
                case "start":
                    _server.Start();
                    Console.WriteLine();
                    break;

                case "stop":
                    _server.Stop();
                    Console.WriteLine();
                    break;

                case "exit":
                    _server.Stop();
                    isRunning = false;
                    Console.WriteLine("Завершение работы.");
                    break;

                default:
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Неизвестная команда.");
                    Console.ResetColor();
                    break;
            }
        }
    }

    private void ShowMenu()
    {
        Console.WriteLine();
        Console.WriteLine("Доступные команды:");
        Console.WriteLine("  start  - Запустить сервер");
        Console.WriteLine("  stop   - Остановить сервер");
        Console.WriteLine("  exit   - Остановить сервер и выйти");
        Console.WriteLine();
    }
}