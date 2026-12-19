
namespace RedDragonGame.Protocol
{
    /// <summary>
    /// Типы сообщений сетевого протокола.
    /// </summary>
    public enum PacketType : byte
    {
        KeyExchange = 0,
        Join = 1,
        Ready = 2,
        Discard = 3,
        PlayCard = 4,
        Respond = 5,
        OrderDrink = 6,
        Skip = 7,
        Drink = 8,

        Welcome = 9,
        Lobby = 10,
        GameStarted = 11,
        Hand = 12,
        Snapshot = 13,
        Events = 14,
        Error = 15,
        GameOver = 16,
        
        ChooseCharacter = 17,
        Characters = 18,
        Prompt = 19
    }
}


