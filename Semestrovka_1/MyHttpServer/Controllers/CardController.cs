using MyHttpServer.DTO_S;
using MyHttpServer.Framework.Attributes;
using MyHttpServer.Framework.Controllers;
using MyHttpServer.Framework.Result;
using MyHttpServer.Framework.Services;
using MyHttpServer.Interfaces;
using MyHttpServer.Mapping;
using MyHttpServer.Models;

namespace MyHttpServer.Controllers;

[Controller("cards")]
public class CardController(ICardService cards, IFilterCookieService filterCookie) : BaseController
{
    private readonly IFilterCookieService _filterCookie = filterCookie;

    [Get("list")]
    public async Task<IActionResult> List(CardSearchQuery query)
    {
        var filter = CardFilterMapper.ToFilter(query);
        var result = await cards.SearchAsync(filter);
        var sets = await cards.GetSetsAsync();

        return PageResult("cards/index.html", new
        {
            IsLoggedIn = CurrentUserId.HasValue,
            Cards = result.Items,
            result.Total,
            result.Page,
            result.TotalPages,
            Nations = Options(CardCatalog.Nations, filter.Nations),
            Types = Options(CardCatalog.Types, filter.Types),
            Rarities = Options(CardCatalog.Rarities, filter.Rarities),
            Sets = Options(sets, [filter.CardSet]),
            Kredits = Enumerable.Range(0, CardCatalog.MaxKredits + 1)
                .Select(k => new FilterOption(
                    k.ToString(),
                    k == CardCatalog.MaxKredits ? "7+" : k.ToString(),
                    filter.Kredits.Contains(k)))
                .ToList(),
            Filter = new
            {
                filter.Search,
                filter.IncludeSpawnable,
                filter.IncludeReserved,
                filter.Sort,
                Desc = filter.Descending
            }
        });
    }

    [Get("search")]
    public async Task<IActionResult> Search(CardSearchQuery query)
    {
        var result = await cards.SearchAsync(CardFilterMapper.ToFilter(query));
        return Json(new
        {
            items = result.Items,
            total = result.Total,
            page = result.Page,
            pageSize = result.PageSize,
            totalPages = result.TotalPages
        });
    }

    [Get("sets")]
    public async Task<IActionResult> Sets()
        => Json(new { items = await cards.GetSetsAsync() });

    [Get("get")]
    public async Task<IActionResult> Get(int id)
    {
        var card = await cards.GetByIdAsync(id);
        return card is null
            ? NotFound("Карточка не найдена")
            : Json(card);
    }

    [Post("add")]
    [Authorize]
    public async Task<IActionResult> Add(CreateCardRequest request)
    {
        var result = await cards.AddAsync(request);
        return result.IsSuccess
            ? Json(result.Value!, 201)
            : BadRequest(result.Error ?? "Не удалось создать карточку");
    }

    [Post("update")]
    [Authorize]
    public async Task<IActionResult> Update(int id, UpdateCardRequest request)
    {
        var result = await cards.UpdateAsync(id, request);

        if (result.IsNotFound)
            return NotFound("Карточка не найдена");

        return result.IsSuccess
            ? Json(result.Value!)
            : BadRequest(result.Error ?? "Не удалось обновить карточку");
    }

    [Post("delete")]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await cards.DeleteAsync(id);

        if (result.IsNotFound)
            return NotFound("Карточка не найдена");

        return result.IsSuccess
            ? Json(new { success = true })
            : BadRequest(result.Error ?? "Не удалось удалить карточку");
    }

    private static List<FilterOption> Options(
        IEnumerable<string> all,
        IEnumerable<string> selected)
    {
        var chosen = selected.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return all
            .Select(value => new FilterOption(value, value, chosen.Contains(value)))
            .ToList();
    }

    private static bool IsEmpty(CardSearchQuery q) =>
        string.IsNullOrWhiteSpace(q.Search) &&
        string.IsNullOrWhiteSpace(q.Nations) &&
        string.IsNullOrWhiteSpace(q.Types) &&
        string.IsNullOrWhiteSpace(q.Rarities) &&
        string.IsNullOrWhiteSpace(q.Kredits) &&
        string.IsNullOrWhiteSpace(q.Set) &&
        string.IsNullOrWhiteSpace(q.Sort) &&
        !q.Desc &&
        !q.IncludeSpawnable &&
        !q.IncludeReserved;

    private static string BuildQueryString(CardSearchQuery q)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(q.Search))
            parts.Add($"search={Uri.EscapeDataString(q.Search)}");
        if (!string.IsNullOrWhiteSpace(q.Nations))
            parts.Add($"nations={Uri.EscapeDataString(q.Nations)}");
        if (!string.IsNullOrWhiteSpace(q.Types))
            parts.Add($"types={Uri.EscapeDataString(q.Types)}");
        if (!string.IsNullOrWhiteSpace(q.Rarities))
            parts.Add($"rarities={Uri.EscapeDataString(q.Rarities)}");
        if (!string.IsNullOrWhiteSpace(q.Kredits))
            parts.Add($"kredits={Uri.EscapeDataString(q.Kredits)}");
        if (!string.IsNullOrWhiteSpace(q.Set))
            parts.Add($"set={Uri.EscapeDataString(q.Set)}");
        if (!string.IsNullOrWhiteSpace(q.Sort))
            parts.Add($"sort={Uri.EscapeDataString(q.Sort)}");
        if (q.Desc)
            parts.Add("desc=true");
        if (q.IncludeSpawnable)
            parts.Add("includeSpawnable=true");
        if (q.IncludeReserved)
            parts.Add("includeReserved=true");
        if (q.Page > 1)
            parts.Add($"page={q.Page}");
        if (q.PageSize != MyHttpServer.Models.CardFilter.DefaultPageSize)
            parts.Add($"pageSize={q.PageSize}");
        return string.Join("&", parts);
    }
}