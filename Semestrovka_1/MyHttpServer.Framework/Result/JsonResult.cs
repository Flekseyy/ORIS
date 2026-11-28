using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace MyHttpServer.Framework.Result;

/// <summary>JSON-ответ</summary>
public class JsonResult(object data, int statusCode = 200) : IActionResult
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public Task ExecuteAsync(ActionContext context) =>
        ResponseWriter.WriteAsync(
            context.Http.Response,
            "application/json; charset=utf-8",
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(data, Options)),
            statusCode);
}
