using System.Collections.Specialized;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Web;

namespace MyHttpServer.Framework.Handlers;

/// <summary>
/// Преобразует значения HTTP-запроса в аргументы метода контроллера.
/// </summary>
public sealed class ParameterBinder
{
    private const int MaxRequestSize = 10 * 1024 * 1024; // 10 МБ

    public object?[] Bind(
        HttpListenerRequest request,
        MethodInfo method,
        IReadOnlyDictionary<string, string>? routeValues = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(method);

        var parameters = method.GetParameters();
        var arguments = new object?[parameters.Length];
        var requestData = ReadValues(request);

        for (var i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];

            // Файл может быть отдельным параметром метода.
            if (parameter.ParameterType == typeof(UploadedFile))
            {
                arguments[i] = parameter.Name is not null
                    ? requestData.Files.GetValueOrDefault(parameter.Name)
                    : null;

                continue;
            }

            if (IsComplexType(parameter.ParameterType))
            {
                arguments[i] = BindComplex(requestData, parameter);
                continue;
            }

            var raw = GetRouteValue(routeValues, parameter.Name)
                      ?? (parameter.Name is null
                          ? null
                          : requestData.Values[parameter.Name]);

            if (raw is null)
            {
                arguments[i] = DefaultFor(parameter);
                continue;
            }

            if (!TryConvert(raw, parameter.ParameterType, out var converted))
            {
                throw new RequestBindingException(
                    $"Параметр '{parameter.Name}' имеет недопустимый формат.");
            }

            arguments[i] = converted;
        }

        return arguments;
    }

    private static string? GetRouteValue(
        IReadOnlyDictionary<string, string>? routeValues,
        string? parameterName)
    {
        if (routeValues is null || parameterName is null)
            return null;

        return routeValues.GetValueOrDefault(parameterName);
    }

    private static bool IsComplexType(Type type)
    {
        var nullable = Nullable.GetUnderlyingType(type) ?? type;

        return nullable != typeof(string)
               && nullable is { IsPrimitive: false, IsEnum: false }
               && nullable != typeof(decimal)
               && !typeof(DateTime).IsAssignableFrom(nullable)
               && nullable != typeof(UploadedFile);
    }

    private static object BindComplex(RequestData data, ParameterInfo parameter)
    {
        var type = Nullable.GetUnderlyingType(parameter.ParameterType)
                   ?? parameter.ParameterType;

        var instance = Activator.CreateInstance(type)
            ?? throw new InvalidOperationException(
                $"Не удалось создать объект параметра типа {type.Name}. " +
                "Нужен открытый конструктор без параметров.");

        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanWrite)
                continue;

            // Если свойство является файлом, берём его из коллекции файлов.
            if (property.PropertyType == typeof(UploadedFile))
            {
                var file = data.Files.GetValueOrDefault(property.Name);

                if (file is not null)
                    property.SetValue(instance, file);

                continue;
            }

            var raw = data.Values[property.Name];

            if (raw is null)
                continue;

            if (!TryConvert(raw, property.PropertyType, out var value))
            {
                throw new RequestBindingException(
                    $"Поле '{property.Name}' имеет недопустимый формат.");
            }

            property.SetValue(instance, value);
        }

        return instance;
    }

    private static RequestData ReadValues(HttpListenerRequest request)
    {
        var data = new RequestData();

        var query = HttpUtility.ParseQueryString(request.Url?.Query ?? string.Empty);

        foreach (var key in query.AllKeys.Where(key => key is not null))
            data.Values[key!] = query[key];

        if (!request.HttpMethod.Equals("POST", StringComparison.OrdinalIgnoreCase)
            || !request.HasEntityBody)
        {
            return data;
        }

        if (request.ContentLength64 > MaxRequestSize)
            throw new RequestBindingException("Размер запроса превышает 10 МБ.");

        var body = ReadBody(request);

        if (MediaTypeHeaderValue.TryParse(request.ContentType, out var contentType))
        {
            if (contentType.MediaType?.Equals(
                    "multipart/form-data",
                    StringComparison.OrdinalIgnoreCase) == true)
            {
                var boundary = contentType.Parameters
                    .FirstOrDefault(p => p.Name.Equals("boundary", StringComparison.OrdinalIgnoreCase))
                    ?.Value?.Trim('"');

                if (string.IsNullOrWhiteSpace(boundary))
                    throw new RequestBindingException("В multipart-запросе отсутствует boundary.");

                ParseMultipart(data, body, boundary, request.ContentEncoding);
                return data;
            }

            if (contentType.MediaType?.Equals(
                    "application/json",
                    StringComparison.OrdinalIgnoreCase) == true)
            {
                AddJson(data.Values, request.ContentEncoding.GetString(body));
                return data;
            }
        }

        var form = HttpUtility.ParseQueryString(request.ContentEncoding.GetString(body));

        foreach (var key in form.AllKeys.Where(key => key is not null))
            data.Values[key!] = form[key];

        return data;
    }

    private static byte[] ReadBody(HttpListenerRequest request)
    {
        using var stream = new MemoryStream();
        var buffer = new byte[8192];
        var totalBytes = 0;

        while (true)
        {
            var read = request.InputStream.Read(buffer, 0, buffer.Length);

            if (read == 0)
                break;

            totalBytes += read;

            if (totalBytes > MaxRequestSize)
                throw new RequestBindingException("Размер запроса превышает 10 МБ.");

            stream.Write(buffer, 0, read);
        }

        return stream.ToArray();
    }

    private static void ParseMultipart(
        RequestData data,
        byte[] body,
        string boundary,
        Encoding textEncoding)
    {
        var boundaryBytes = Encoding.ASCII.GetBytes("--" + boundary);
        var headerSeparator = new byte[] { 13, 10, 13, 10 };
        var lineBreak = new byte[] { 13, 10 };

        var position = FindBytes(body, boundaryBytes, 0);

        if (position < 0)
            throw new RequestBindingException("Некорректный multipart-запрос.");

        while (position >= 0)
        {
            position += boundaryBytes.Length;

            // Конец multipart-запроса.
            if (position + 1 < body.Length
                && body[position] == '-'
                && body[position + 1] == '-')
            {
                break;
            }

            // После boundary должен идти CRLF.
            if (!Matches(body, lineBreak, position))
                throw new RequestBindingException("Некорректная структура multipart-запроса.");

            position += lineBreak.Length;

            var headersEnd = FindBytes(body, headerSeparator, position);

            if (headersEnd < 0)
                throw new RequestBindingException("Не удалось прочитать заголовки multipart.");

            var headersText = Encoding.Latin1.GetString(
                body, position, headersEnd - position);

            var headers = ParseHeaders(headersText);

            var contentStart = headersEnd + headerSeparator.Length;
            var nextBoundary = FindBytes(body, boundaryBytes, contentStart);

            if (nextBoundary < 0)
                throw new RequestBindingException("Не найден конец multipart-части.");

            // CRLF перед следующим boundary не относится к содержимому.
            var contentLength = nextBoundary - contentStart - lineBreak.Length;

            if (contentLength < 0)
                throw new RequestBindingException("Некорректная multipart-часть.");

            var disposition = headers.GetValueOrDefault("Content-Disposition");

            if (ContentDispositionHeaderValue.TryParse(disposition, out var contentDisposition))
            {
                var name = contentDisposition.Name?.Trim('"');

                if (!string.IsNullOrEmpty(name))
                {
                    var fileName = contentDisposition.FileName?.Trim('"')
                                   ?? contentDisposition.FileNameStar?.Trim('"');

                    if (!string.IsNullOrEmpty(fileName))
                    {
                        var content = new byte[contentLength];

                        Buffer.BlockCopy(
                            body, contentStart,
                            content, 0,
                            contentLength);

                        data.Files[name] = new UploadedFile
                        {
                            FileName = Path.GetFileName(fileName),
                            ContentType = headers.GetValueOrDefault("Content-Type") ?? string.Empty,
                            Content = content
                        };
                    }
                    else
                    {
                        data.Values[name] = textEncoding.GetString(
                            body, contentStart, contentLength);
                    }
                }
            }

            position = nextBoundary;
        }
    }

    private static Dictionary<string, string> ParseHeaders(string headersText)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in headersText.Split("\r\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = line.IndexOf(':');

            if (separator <= 0)
                continue;

            var name = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            headers[name] = value;
        }

        return headers;
    }

    private static int FindBytes(byte[] source, byte[] pattern, int startIndex)
    {
        for (var i = startIndex; i <= source.Length - pattern.Length; i++)
        {
            if (Matches(source, pattern, i))
                return i;
        }

        return -1;
    }

    private static bool Matches(byte[] source, byte[] pattern, int index)
    {
        if (index < 0 || index + pattern.Length > source.Length)
            return false;

        for (var i = 0; i < pattern.Length; i++)
        {
            if (source[index + i] != pattern[i])
                return false;
        }

        return true;
    }

    private static void AddJson(NameValueCollection values, string body)
    {
        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            throw new RequestBindingException("Тело запроса содержит некорректный JSON.");
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new RequestBindingException("Тело JSON-запроса должно быть объектом.");

            foreach (var property in document.RootElement.EnumerateObject())
            {
                values[property.Name] = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Number => property.Value.GetRawText(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    JsonValueKind.Null => string.Empty,
                    _ => throw new RequestBindingException(
                        $"Поле '{property.Name}' должно содержать простое значение.")
                };
            }
        }
    }

    private static bool TryConvert(string raw, Type type, out object? value)
    {
        var nullable = Nullable.GetUnderlyingType(type);
        var target = nullable ?? type;
        value = null;

        if (target == typeof(string))
        {
            value = raw;
            return true;
        }

        if (raw.Length == 0)
            return nullable is not null;

        try
        {
            if (target == typeof(bool))
            {
                switch (raw.ToLowerInvariant())
                {
                    case "true" or "on" or "1":
                        value = true;
                        return true;

                    case "false" or "off" or "0":
                        value = false;
                        return true;

                    default:
                        return false;
                }
            }

            if (target.IsEnum)
            {
                if (!Enum.TryParse(target, raw, ignoreCase: true, out var enumValue))
                    return false;

                value = enumValue;
                return true;
            }

            value = Convert.ChangeType(raw, target, CultureInfo.InvariantCulture);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (InvalidCastException)
        {
            return false;
        }
        catch (OverflowException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static object? DefaultFor(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue)
            return parameter.DefaultValue;

        var type = parameter.ParameterType;

        return type.IsValueType && Nullable.GetUnderlyingType(type) is null
            ? Activator.CreateInstance(type)
            : null;
    }

    private sealed class RequestData
    {
        public NameValueCollection Values { get; } =
            new(StringComparer.OrdinalIgnoreCase);

        public Dictionary<string, UploadedFile> Files { get; } =
            new(StringComparer.OrdinalIgnoreCase);
    }
}
/// <summary>
/// Файл, полученный из multipart/form-data.
/// </summary>
public sealed class UploadedFile
{
    public string FileName { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;

    public byte[] Content { get; init; } = [];

    public long Length => Content.Length;
}