using System.Net;
using MyHttpServer.DTO_S;

namespace MyHttpServer.Interfaces;

/// <summary>Сохраняет последние фильтры каталога в cookie, чтобы
/// при следующем открытии /cards/list они восстановились.</summary>
public interface IFilterCookieService
{
    CardSearchQuery? Read(HttpListenerRequest request);
    void Write(HttpListenerResponse response, CardSearchQuery query);
    void Clear(HttpListenerResponse response);
}