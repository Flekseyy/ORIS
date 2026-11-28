using System.Net;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Interfaces;
using MyHttpServer.Framework.Result;

namespace MyHttpServer.Framework.Controllers;

public abstract class BaseController
{
    protected HttpListenerContext? Context{get; private set;}
    private IUserSessionService SessionService { get; set; } = null!;
    
    public void Initialize(HttpListenerContext context,
        IUserSessionService sessionService)
    {
        Context = context;
        SessionService = sessionService;
    }
    /// <summary>Id вошедшего пользователя или null (cookie нет, сессия неизвестна или истекла)</summary>
    protected int? CurrentUserId => SessionService.GetUserId(SessionCookie.Read(Context!.Request));

    /// <summary>Создаёт сессию и кладёт её id в cookie ответа. Вызывать до возврата результата</summary>
    protected void SignIn(int userId)
    {
        SessionCookie.Set(Context!, SessionService.CreateSession(userId));
    }

    /// <summary>Удаляет сессию на сервере и просит браузер забыть cookie</summary>
    protected void SignOut()
    {
        SessionService.RemoveSession(SessionCookie.Read(Context!.Request));
        SessionCookie.Clear(Context);
    }

    protected static IActionResult Json(object data, int statusCode = 200) => new JsonResult(data, statusCode);
    protected static IActionResult BadRequest(string message) => new JsonResult(new { error = message }, 400);
    protected static IActionResult NotFound(string message) => new JsonResult(new { error = message }, 404);
    protected static IActionResult PageResult(string path, object model) => new PageResult(path, model);
    protected IActionResult Redirect(string url) => new RedirectResult(url);
    //protected static IActionResult View(string viewName) => new ViewResult(viewName); Пока не исползуется
    protected static IHttpResponseTypeResult Html(string html) => new HtmlResult(html);
}