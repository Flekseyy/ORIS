using RedDragonGame.Core.Tavern;
using RedDragonGame.Server;

var minPlayers = args.Length > 0 && int.TryParse(args[0], out var n) ? Math.Clamp(n, 2, 4) : 4;
var catalogPath = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "catalog.json");
if (!File.Exists(catalogPath))
{
    Console.WriteLine($"Не найден каталог карт: {catalogPath}");
    return;
}
var catalog = CardCatalog.FromFile(catalogPath);
foreach (var c in catalog.Characters.Keys)
    Console.WriteLine($"Колода {c}: {catalog.DeckSize(c)} карт" + (catalog.DeckSize(c) == 40 ? "" : "  (ожидается 40)"));
Console.WriteLine($"Колода выпивки: {catalog.DrinkDeckSize} карт");


var server = new GameServer(catalog, port: 8888, minPlayers: minPlayers);
Console.WriteLine($"Шифрование AES-256-GCM включено. Игра начнётся, когда готовы {minPlayers} игрока(ов).");

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

await server.RunAsync(cts.Token);
