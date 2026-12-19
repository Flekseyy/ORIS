namespace RedDragonGame.Client;

public static class Img
{
    /// <summary>Портрет персонажа</summary>
    public static string Portrait(string characterId) => "images/" + characterId.ToLowerInvariant() switch
    {
        "fiona"  => "fionastory.png",
        "gerki"  => "ger_story.png",
        "deirdre"=> "dei_story.png",
        "zot"    => "zot_story.png",
        _ => "EP3.png"
    };
}
