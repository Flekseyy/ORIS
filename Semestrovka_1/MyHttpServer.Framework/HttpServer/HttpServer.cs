using System.Net;
using System.Text;
using System.Text.Json;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Configuration;
using MyHttpServer.Framework.Handlers;
using MyHttpServer.Framework.Services;

namespace MyHttpServer.Framework.HttpServer;

/// <summary>HTTP-сервер: принимает соединения и передаёт запросы цепочке обработчиков</summary>
public sealed class HttpServer
{
    private readonly HttpListener _listener = new();
    private readonly Handler _requestHandler;
    private bool _isRunning;

    public HttpServer(ServiceRegistry services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var staticDirectory = Path.Combine(AppContext.BaseDirectory, "static");
        var files = new PathFinder(staticDirectory);
        var rootRedirectHandler = new RootRedirectHandler();
        var controllerHandler = new ControllerHandler(files, services);
        var staticFilesHandler = new StaticFilesHandler(files);
        var notFoundHandler = new NotFoundHandler(files);
        
        rootRedirectHandler.Successor = controllerHandler;
        controllerHandler.Successor = staticFilesHandler;
        staticFilesHandler.Successor = notFoundHandler;
        _requestHandler = rootRedirectHandler;
    }

    public void Start()
    {
        if (_listener.IsListening)
        {
            Log("Сервер уже запущен.");
            return;
        }

        try
        {
          
            var settings = Setting.GetInstance().Server;
            var subPath = (settings.Path ?? string.Empty).Trim().Trim('/');
            
            var hostDoker = Environment.GetCommandLineArgs().Contains("--docker")
                ? "+"
                : settings.Host;
            var host = settings.Host;
            var urlDoker = string.IsNullOrEmpty(subPath)
                ? $"http://{hostDoker}:{settings.Port}/"
                : $"http://{hostDoker}:{settings.Port}/{subPath}/";
            var url = $"http://{host}:{settings.Port}/";
            if (!_listener.Prefixes.Contains(urlDoker, StringComparer.OrdinalIgnoreCase))
                _listener.Prefixes.Add(urlDoker);

            _listener.Start();
            _isRunning = true;

            Log($"Сервер запущен: {url}");
            _ = Task.Run(ListenLoopAsync);

        }
        catch (HttpListenerException exception)
        {
            LogError($"Ошибка запуска HTTP-сервера: {exception.Message}");
        }
        catch (Exception exception)
        {
            LogError($"Ошибка запуска HTTP-сервера: {exception}");
        }
    }

    private async Task ListenLoopAsync()
    {
        while (_isRunning)
        {
            try
            {
                var context = await _listener.GetContextAsync();
                _ = Task.Run(() => HandleRequestAsync(context));
            }
            catch (HttpListenerException) when (!_isRunning)
            {
                break;
            }
            catch (ObjectDisposedException) when (!_isRunning)
            {
                break;
            }
            catch (Exception exception)
            {
                LogError($"Ошибка ожидания HTTP-запроса: {exception}");
            }
        }

        Log("Цикл приёма запросов завершён.");
    }

    private async Task HandleRequestAsync(HttpListenerContext context)
    {
        try
        {
            Log($"{context.Request.HttpMethod} {context.Request.RawUrl}");
            await _requestHandler.HandleRequest(context);
        }
        catch (Exception exception)
        {
            LogError($"Ошибка обработки запроса {context.Request.RawUrl}: {exception}");
            await TryWriteInternalServerErrorAsync(context);
        }
    }

    private static async Task TryWriteInternalServerErrorAsync(HttpListenerContext context)
    {
        var response = context.Response;

        try
        {
            var acceptsJson = context.Request.AcceptTypes?.Any(type =>
                type.Contains("application/json", StringComparison.OrdinalIgnoreCase) ||
                type.Contains("application/problem+json", StringComparison.OrdinalIgnoreCase)) == true;

            var body = acceptsJson
                ? JsonSerializer.SerializeToUtf8Bytes(new
                {
                    error = "internal_server_error",
                    message = "Внутренняя ошибка сервера."
                })
                : Encoding.UTF8.GetBytes("500 — Внутренняя ошибка сервера.");

            response.StatusCode = 500;
            response.ContentType = acceptsJson
                ? "application/json; charset=utf-8"
                : "text/plain; charset=utf-8";
            response.ContentLength64 = body.Length;
            await response.OutputStream.WriteAsync(body.AsMemory());
        }
        catch
        {
            // Ответ мог быть уже частично отправлен или соединение могло закрыться
        }
        finally
        {
            try
            {
                response.Close();
            }
            catch
            {
                // Соединение уже закрыто
            }
        }
    }

    public void Stop()
    {
        if (!_listener.IsListening)
        {
            Log("Сервер не запущен.");
            return;
        }

        Log("Остановка сервера...");
        _isRunning = false;
        _listener.Stop();
        Log("Ресурсы сервера освобождены.");
    }

    private static void Log(string message)
    {
        WriteColored(message, ConsoleColor.Green);
    }

    private static void LogError(string message)
    {
        WriteColored(message, ConsoleColor.Red);
    }

    private static void WriteColored(string message, ConsoleColor color)
    {
        var previousColor = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = color;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
        finally
        {
            Console.ForegroundColor = previousColor;
        }
    }
}