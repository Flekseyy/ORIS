using System.Reflection;

namespace MyHttpServer.Framework.Configuration;

public sealed class RouteInfo
{
    public MethodInfo Method { get; init; } = null!;
    public Type ControllerType { get; init; } = null!;
    public string HttpMethod { get; init; } = string.Empty;
}
