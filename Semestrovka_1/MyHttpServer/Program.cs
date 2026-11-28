using MiniHttpServer.ORM;
using MyHttpServer.Framework.Authentication;
using MyHttpServer.Framework.Configuration;
using MyHttpServer.Framework.HttpServer;
using MyHttpServer.Framework.Interfaces;
using MyHttpServer.Framework.Services; // ← добавь этот using
using MyHttpServer.Interfaces;
using MyHttpServer.Models;
using MyHttpServer.Repositories;
using MyHttpServer.Services;

namespace MyHttpServer;

public static class Program
{
    public static void Main(string[] args)
    {
        Console.Clear();
        var orm = new OrmContext(Setting.GetInstance().Server.GetConnectionString());
        var enums = new PgEnumLabels(orm);
        var cardReader = new CardReadRepository(orm);
        var cardWriter = new CardWriteRepository(orm, enums);
        var cardValidator = new CardValidator();
        var cardService = new CardService(cardReader, cardWriter, cardValidator, new ImageValidator());
        var filterCookieService = new FilterCookieService();
        var services = new ServiceRegistry()
            .Add<IUserSessionService>(new UserSessionService())
            .Add<IPasswordHasher>(new PasswordHasher())
            .Add<IUserRepository>(new UserRepository(orm))
            .Add<ICardService>(cardService)
            .Add<IFilterCookieService>(filterCookieService)
            .Add<IReturnUrlService>(new ReturnUrlService());

        var server = new HttpServer(services);

        if (args.Contains("--docker"))
        {
            server.Start();
            Thread.Sleep(Timeout.Infinite);
        }
        else
        {
            var consoleManager = new ConsoleManager(server);
            consoleManager.Run();
        }
    }
}