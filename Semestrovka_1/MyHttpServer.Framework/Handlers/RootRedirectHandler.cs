using System.Net;

namespace MyHttpServer.Framework.Handlers;

public class RootRedirectHandler(string target = "/cards/list") : Handler
{
    public override async Task HandleRequest(HttpListenerContext context)
    {
        var request = context.Request;
        var isRoot = request.Url!.LocalPath.Trim('/').Length == 0;
        var isReadMethod = request.HttpMethod is "GET" or "HEAD";
        if (isRoot && isReadMethod)
        {
            context.Response.StatusCode = 302;
            context.Response.RedirectLocation = target;
            context.Response.Close();
            return;
        }
        await Successor.HandleRequest(context);
    }
}