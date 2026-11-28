namespace MyHttpServer.Framework.Services;
/// <summary>
/// Простейший реестр сервисов без DI-контейнера. Экземпляры регистрируются один раз при запуске,
/// контроллеры создаются на каждый запрос, а параметры их конструктора берутся из реестра
/// </summary>
public sealed class ServiceRegistry
{
    private readonly Dictionary<Type, object> _services = new();

    public ServiceRegistry Add<TService>(TService instance) where TService : class
    {
        ArgumentNullException.ThrowIfNull(instance);
        _services[typeof(TService)] = instance;
        return this;
    }

    public TService Get<TService>() where TService : class
        => (TService)Get(typeof(TService));

    private object Get(Type serviceType)
        => _services.TryGetValue(serviceType, out var service)
            ? service
            : throw new InvalidOperationException($"Сервис {serviceType.Name} не зарегистрирован.");

    /// <summary>Создаёт объект через конструктор с наибольшим числом параметров, подставляя сервисы из реестра</summary>
    public object Create(Type type)
    {
        var constructor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault()
                          ?? throw new InvalidOperationException($"У {type.Name} нет открытого конструктора.");

        var arguments = constructor.GetParameters().Select(p => Get(p.ParameterType)).ToArray();
        return constructor.Invoke(arguments);
    }
}
