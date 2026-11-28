using System.Reflection;
using System.Text.RegularExpressions;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Configuration;

namespace MyHttpServer.Framework.HttpServer;

/// <summary>
/// Собирает маршруты контроллеров при первом обращении и сопоставляет с ними HTTP-запросы.
/// Поддерживает как обычные маршруты, так и параметры вида {id}.
/// </summary>
public static class RouteInitializer
{
    private static readonly Dictionary<string, RouteInfo> ExactRoutes = new(StringComparer.OrdinalIgnoreCase);
    private static readonly List<ParameterizedRoute> ParameterizedRoutes = [];
    private static readonly HashSet<string> RegisteredSignatures = new(StringComparer.OrdinalIgnoreCase);

    static RouteInitializer()
    {
        BuildRoutes();
    }

    /// <summary>
    /// Совместимый overload для вызовов, которым не нужны значения параметров маршрута.
    /// </summary>
    public static bool TryGetRoute(string httpMethod, string path, out RouteInfo routeInfo)
        => TryGetRoute(httpMethod, path, out routeInfo, out _);

    /// <summary>
    /// Ищет маршрут и возвращает значения параметров, извлечённые из URL.
    /// </summary>
    public static bool TryGetRoute(
        string httpMethod,
        string path,
        out RouteInfo routeInfo,
        out IReadOnlyDictionary<string, string> routeValues)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(httpMethod);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var method = httpMethod.Trim().ToUpperInvariant();
        var normalizedPath = NormalizePath(path);
        var key = $"{method} {normalizedPath}";

        if (ExactRoutes.TryGetValue(key, out routeInfo!))
        {
            routeValues = EmptyRouteValues;
            return true;
        }

        foreach (var registeredRoute in ParameterizedRoutes)
        {
            if (!registeredRoute.Route.HttpMethod.Equals(method, StringComparison.OrdinalIgnoreCase))
                continue;

            var match = registeredRoute.Pattern.Match(normalizedPath);
            if (!match.Success)
                continue;

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var parameterName in registeredRoute.ParameterNames)
            {
                values[parameterName] = Uri.UnescapeDataString(match.Groups[parameterName].Value);
            }

            routeInfo = registeredRoute.Route;
            routeValues = values;
            return true;
        }

        routeInfo = null!;
        routeValues = EmptyRouteValues;
        return false;
    }

    private static readonly IReadOnlyDictionary<string, string> EmptyRouteValues =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    private static void BuildRoutes()
    {
        var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();

        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            types = exception.Types.OfType<Type>().ToArray();
        }

        foreach (var type in types)
        {
            var controllerAttribute = type.GetCustomAttribute<ControllerAttribute>();
            if (controllerAttribute is null)
                continue;

            var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            foreach (var method in methods)
            {
                RegisterRoute(
                    type,
                    method,
                    controllerAttribute.Route,
                    method.GetCustomAttribute<GetAttribute>()?.Route,
                    "GET");

                RegisterRoute(
                    type,
                    method,
                    controllerAttribute.Route,
                    method.GetCustomAttribute<PostAttribute>()?.Route,
                    "POST");
            }
        }
    }

    private static void RegisterRoute(
        Type controllerType,
        MethodInfo method,
        string controllerRoute,
        string? methodRoute,
        string httpMethod)
    {
        if (string.IsNullOrWhiteSpace(methodRoute))
            return;

        var fullPath = BuildPath(controllerRoute, methodRoute);
        var signature = BuildSignature(httpMethod, fullPath);

        if (!RegisteredSignatures.Add(signature))
        {
            throw new InvalidOperationException(
                $"Дублирующийся маршрут: {httpMethod} {fullPath} ({controllerType.Name}.{method.Name})");
        }

        var route = new RouteInfo
        {
            ControllerType = controllerType,
            Method = method,
            HttpMethod = httpMethod
        };

        var (pattern, parameterNames) = BuildParameterizedPattern(httpMethod, fullPath);

        if (parameterNames.Count == 0)
        {
            ExactRoutes.Add($"{httpMethod} {fullPath}", route);
            return;
        }

        var routeRegex = new Regex(
            $"\\A{pattern}\\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        ParameterizedRoutes.Add(new ParameterizedRoute(route, routeRegex, parameterNames));
    }


    /// <summary>
    /// Преобразует сегменты маршрута в regex
    /// </summary>
    private static (string Pattern, IReadOnlyList<string> ParameterNames) BuildParameterizedPattern(
        string httpMethod,
        string fullPath)
    {
        var patternSegments = new List<string>();
        var parameterNames = new List<string>();

        foreach (var segment in fullPath.Split('/').Skip(1))
        {
            var parameterMatch = Regex.Match(
                segment,
                @"^\{(?<name>[A-Za-z_][A-Za-z0-9_]*)\}$",
                RegexOptions.CultureInvariant);

            if (parameterMatch.Success)
            {
                var parameterName = parameterMatch.Groups["name"].Value;
                if (parameterNames.Contains(parameterName, StringComparer.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"Повторяющееся имя параметра в маршруте {httpMethod} {fullPath}");
                }

                parameterNames.Add(parameterName);
                patternSegments.Add($"(?<{parameterName}>[^/]+)");
                continue;
            }
            
            if (segment.Contains('{') || segment.Contains('}'))
            {
                throw new InvalidOperationException(
                    $"Некорректный шаблон маршрута: {httpMethod} {fullPath}");
            }

            patternSegments.Add(Regex.Escape(segment));
        }

        return ("/" + string.Join("/", patternSegments), parameterNames);
    }

    private static string BuildPath(string controllerRoute, string methodRoute)
    {
        var segments = new[] { controllerRoute, methodRoute }
            .Where(segment => !string.IsNullOrWhiteSpace(segment))
            .Select(segment => segment.Trim('/'));

        return NormalizePath("/" + string.Join("/", segments));
    }

    private static string NormalizePath(string path)
    {
        var normalized = "/" + path.Trim().Trim('/');
        return normalized.Length == 0 ? "/" : normalized;
    }

    private static string BuildSignature(string httpMethod, string path)
    {
        var normalizedTemplate = Regex.Replace(path, @"\{[A-Za-z_][A-Za-z0-9_]*\}", "{}");
        return $"{httpMethod.ToUpperInvariant()} {normalizedTemplate}";
    }

    private sealed record ParameterizedRoute(
        RouteInfo Route,
        Regex Pattern,
        IReadOnlyList<string> ParameterNames);
}
