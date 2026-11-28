using MyHttpServer.DTO_S;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Result;
using MyHttpServer.Framework.Services;
using MyHttpServer.Interfaces;
using MyHttpServer.Mapping;
using MyHttpServer.Models;

namespace MyHttpServer.Controllers;

[Controller("admin")]
[Authorize]
public class AdminController(ICardService cards, IReturnUrlService returnUrl) : BaseController
{
    [Get("card")]
    public async Task<IActionResult> Index()
    {
        // Запоминаем текущий URL с query как "точку возврата"
        var currentUrl = Context!.Request.Url?.PathAndQuery ?? "/admin/card";
        returnUrl.Remember(Context.Response, currentUrl);

        var summaries = await cards.GetSummariesAsync();
        return PageResult("/admin/index.html", new { Cards = summaries });
    }

    [Get("card/add")]
    public Task<IActionResult> AddForm()
        => BuildCardFormAsync(new CardResponse(), isEdit: false);

    [Post("card/add")]
    public async Task<IActionResult> Add(CreateCardRequest request, string? returnUrl = null)
    {
        var result = await cards.AddAsync(request);
        if (!result.IsSuccess)
        {
            var formCard = CardMapper.ToResponse(request);
            return await BuildCardFormAsync(formCard, isEdit: false, result.Error, returnUrl);
        }
        return Redirect(returnUrl ?? "/admin/card");
    }

    [Get("card/edit/{id}")]
    public async Task<IActionResult> EditForm(int id)
    {
        var card = await cards.GetByIdAsync(id);
        if (card is null)
            return Redirect("/admin/card");
        return await BuildCardFormAsync(card, isEdit: true);
    }

    [Post("card/edit/{id}")]
    public async Task<IActionResult> Edit(int id, UpdateCardRequest request, string? returnUrl = null)
    {
        var result = await cards.UpdateAsync(id, request);
        if (result.IsNotFound)
            return Redirect("/admin/card");
        if (!result.IsSuccess)
        {
            var formCard = CardMapper.ToResponse(request);
            formCard.Id = id;
            return await BuildCardFormAsync(formCard, isEdit: true, result.Error, returnUrl);
        }
        return Redirect(returnUrl ?? "/admin/card");
    }

    [Post("card/delete/{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        await cards.DeleteAsync(id);
        var back = returnUrl.Consume(Context!.Request) ?? "/admin/card";
        return Redirect(back);
    }

    private async Task<IActionResult> BuildCardFormAsync(
        CardResponse card,
        bool isEdit,
        string? error = null,
        string? returnUrlOverride = null)
    {
        var sets = await cards.GetSetCodesAsync();
        // Берём returnUrl из cookie или из параметра
        var savedReturnUrl = returnUrlOverride ?? returnUrl.Read(Context!.Request) ?? "/admin/card";
        
        return PageResult("/admin/card-form.html", new
        {
            Card = card,
            IsEdit = isEdit,
            Sets = sets,
            Nations = CardCatalog.Nations,
            Types = CardCatalog.Types,
            Rarities = CardCatalog.Rarities,
            Error = error,
            ReturnUrl = savedReturnUrl
        });
    }
}