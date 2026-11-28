using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Result;
using MyHttpServer.Framework.Services;
using MyHttpServer.Interfaces;

namespace MyHttpServer.Controllers;

[Controller("auth")]
public sealed class AuthController(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IReturnUrlService returnUrl) : BaseController
{
    [Get("signin")]
    public IActionResult SignInPage(string? error = null)
        => PageResult("auth/signin.html", new { Error = error });

    [Post("login")]
    public async Task<IActionResult> Login(string login, string password)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            return Redirect(SignInUrl("Заполните все поля"));
        }

        var user = await users.GetByLoginAsync(login);
        if (user is null || !passwordHasher.Verify(password, user.PasswordHash))
        {
            return Redirect(SignInUrl("Неверный логин или пароль"));
        }

        if (passwordHasher.NeedsRehash(user.PasswordHash))
        {
            var upgradedHash = passwordHasher.Hash(password);
            await users.UpdatePasswordHashAsync(user.Id, upgradedHash);
        }

        SignIn(user.Id);
        var back = returnUrl.Consume(Context!.Request) ?? "/admin/card";
        return Redirect(back);
    }

    [Post("logout")]
    [Authorize]
    public IActionResult Logout()
    {
        SignOut();
        return Redirect("/");
    }

    private static string SignInUrl(string error)
        => "/auth/signin?error=" + Uri.EscapeDataString(error);
}