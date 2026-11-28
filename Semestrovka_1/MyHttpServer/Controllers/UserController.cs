using MiniHttpServer.ORM;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Result;
using MyHttpServer.Interfaces;
using MyHttpServer.Repositories;

namespace MyHttpServer.Controllers;


[Controller("user")]
public class UserController(IUserRepository users) : BaseController
{
    [Get("list")]
    public async Task<IActionResult> List()
    {
        var all = await users.GetAllAsync();
        return PageResult("testTemplate/test.html", new { Users = all });
    }

    [Get("profile")]
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await users.GetByIdAsync(CurrentUserId!.Value);
        return Json(new { userId = CurrentUserId, user });
    }
}
