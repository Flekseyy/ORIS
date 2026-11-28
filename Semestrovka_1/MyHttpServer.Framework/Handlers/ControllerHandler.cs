using System.Net;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.Json;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.HttpServer;
using MyHttpServer.Framework.Interfaces;
using MyHttpServer.Framework.Result;
using MyHttpServer.Framework.Services;

namespace MyHttpServer.Framework.Handlers;

/// <summary>
/// Находит действие контроллера, проверяет авторизацию, связывает параметры запроса,
/// вызывает действие и выполняет полученный результат.
/// </summary>
public sealed class ControllerHandler(PathFinder files, ServiceRegistry services) : Handler
{
    private readonly ParameterBinder _parameterBinder = new();
    private readonly IUserSessionService _sessions = services.Get<IUserSessionService>();

    public override async Task HandleRequest(HttpListenerContext context)
    {
        var request = context.Request;
        if (!RouteInitializer.TryGetRoute(
                request.HttpMethod,
                request.Url!.LocalPath,
                out var route,
                out var routeValues))
        {
            await Successor.HandleRequest(context);
            return;
        }

        if (!IsAuthorized(request, route.ControllerType, route.Method))
        {
            await WriteErrorAsync(context, "unauthorized", 401);
            return;
        }

        var controller = services.Create(route.ControllerType) as BaseController
            ?? throw new InvalidOperationException(
                $"{route.ControllerType.Name} должен наследоваться от BaseController");

        controller.Initialize(context, _sessions);

        object?[] arguments;
        try
        {
            arguments = _parameterBinder.Bind(request, route.Method, routeValues);
        }
        catch (RequestBindingException exception)
        {
            await WriteErrorAsync(context, exception.Message, 400);
            return;
        }

        object? result;
        try
        {
            result = route.Method.Invoke(controller, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }

        if (result is Task task)
        {
            await task;
            result = task.GetType().IsGenericType
                ? task.GetType().GetProperty("Result")?.GetValue(task)
                : null;
        }

        switch (result)
        {
            case IActionResult action:
                await action.ExecuteAsync(new ActionContext(context, files));
                break;
            case IHttpResponseTypeResult html:
                await html.ExecuteAsync(context);
                break;
            default:
                throw new InvalidOperationException(
                    $"{route.ControllerType.Name}.{route.Method.Name} должен возвращать IActionResult, " +
                    $"но вернул {result?.GetType().Name ?? "null"}");
        }
    }

    private static Task WriteErrorAsync(HttpListenerContext context, string message, int statusCode)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(new { error = message });
        return ResponseWriter.WriteAsync(
            context.Response,
            "application/json; charset=utf-8",
            payload,
            statusCode);
    }

    private bool IsAuthorized(HttpListenerRequest request, Type controllerType, MethodInfo method)
    {
        var requiresAuthorization =
            controllerType.IsDefined(typeof(AuthorizeAttribute), inherit: true) ||
            method.IsDefined(typeof(AuthorizeAttribute), inherit: true);

        return !requiresAuthorization || _sessions.GetUserId(SessionCookie.Read(request)).HasValue;
    }
}
