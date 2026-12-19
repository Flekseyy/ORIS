using RedDragonGame.Core.Enum_s;
using RedDragonGame.Core.Event_s;
using RedDragonGame.Core.Record_s;
using RedDragonGame.Core.Tavern;
using RedDragonGame.Protocol.DTO_s;
using RedDragonGame.Protocol.Messages;

namespace RedDragonGame.Protocol.Mapping;

/// <summary>Преобразует состояние движка в сообщения протокола</summary>
public static class TavernMapper
{
    private static CardInfo ToCardInfo(CardInstance card) => new()
    {
        Id = card.Uid,
        Title = card.Def.Title,
        Kind = card.Def.Kind.ToString(),
        DefId = card.Def.Id,
        Text = card.Def.Text
    };

    public static HandMessage ToHandMessage(TavernPlayer player) => new()
    {
        Cards = player.Hand.Select(ToCardInfo).ToList()
    };

    private static PlayerInfo ToPlayerInfo(TavernPlayer p, string name) => new()
    {
        Id = p.Id, Name = name,
        Fortitude = p.Fortitude, Alcohol = p.Alcohol, Gold = p.Gold,
        HandCount = p.HandCount, DrinkCount = p.DrinkStackCount, IsOut = p.IsOut,
        CharacterId = p.Character.Id.ToString(), CharacterName = p.Character.Name,
        DeckCount = p.DeckCount, DiscardCount = p.DiscardCount
    };

    public static SnapshotMessage ToSnapshot(TavernEngine engine, Func<TavernPlayer, string> nameSelector)
    {
        var pending = engine.Pending;
        return new SnapshotMessage
        {
            Phase = engine.Phase.ToString(),
            CurrentPlayerId = engine.CurrentPlayerId,
            ActingPlayerId = pending?.WaitingPlayerId ?? engine.CurrentPlayerId,
            Players = engine.Players.Select(p => ToPlayerInfo(p, nameSelector(p))).ToList(),
            DrawPileCount = engine.DrinkDeckCount,
            DiscardPileCount = engine.DrinkDiscardCount,
            TavernGold = engine.TavernGold,
            PendingKind = pending?.Kind.ToString() ?? string.Empty,
            PendingOwnerId = pending?.OwnerId ?? string.Empty,
            PendingDefId = pending?.CardId ?? string.Empty,
            PendingTitle = pending?.Title ?? string.Empty,
            PendingTargetId = pending?.TargetId ?? string.Empty,
            PendingDrinkerId = pending?.DrinkerId ?? string.Empty
        };
    }
    public static PromptMessage ToPrompt(TavernEngine engine, string playerId)
    {
        var drink = engine.GetDrinkPreview(playerId);
        return new PromptMessage
        {
            Options = engine.GetReactionOptions(playerId)
                .Select(o => new ReactionOptionInfo { CardId = o.CardUid, Mode = o.Mode, NeedsTarget = o.NeedsTarget })
                .ToList(),
            HasDrink = drink is not null,
            DrinkTitle = drink?.Title ?? string.Empty,
            DrinkAlcohol = drink?.Alcohol ?? 0,
            DrinkFortitude = drink?.FortitudeDelta ?? 0
        };
    }

    public static CharactersMessage ToCharacters(CardCatalog catalog, IReadOnlyDictionary<CharacterId, string> takenBy) => new()
    {
        Characters = catalog.Characters.Values.Select(c => new CharacterDto
        {
            Id = c.Id.ToString(), Name = c.Name, Description = c.Description, PortraitKey = c.PortraitKey,
            TakenBy = takenBy.TryGetValue(c.Id, out var who) ? who : string.Empty
        }).ToList()
    };

    public static EventsMessage ToEventsMessage(IReadOnlyList<TavernEvent> events) => new()
    {
        Items = events.Select(ToEventInfo).ToList()
    };

    private static EventInfo ToEventInfo(TavernEvent e)
    {
        var info = new EventInfo { Kind = e.GetType().Name };
        switch (e)
        {
            case TurnStarted x: info.ActorId = x.PlayerId; break;
            case CardsDiscarded x: info.ActorId = x.PlayerId; info.Count = x.Count; break;
            case CardsDrawn x: info.ActorId = x.PlayerId; info.Count = x.Count; break;
            case DeckReshuffled x: info.ActorId = x.PlayerId; break;
            case DrinkOrdered x: info.ActorId = x.OrdererId; info.TargetId = x.TargetId; break;
            case DrinkDeckReshuffled x: info.Count = x.PaidPerPlayer; break;
            case DrinkRevealed x:
                info.ActorId = x.PlayerId; info.DefId = x.DrinkId; info.DrinkTitle = x.Title;
                info.AlcoholDelta = x.Alcohol; info.FortitudeDelta = x.FortitudeDelta; break;
            case Sobered x: info.ActorId = x.PlayerId; info.Count = x.Amount; break;
            case StatsChanged x:
                info.ActorId = x.PlayerId; info.FortitudeDelta = x.Fortitude; info.AlcoholDelta = x.Alcohol; info.GoldDelta = x.Gold; break;
            case ContestResult x: info.WinnerId = x.WinnerId ?? string.Empty; break;
            case PlayerEliminated x: info.ActorId = x.PlayerId; info.Reason = x.Reason.ToString(); break;
            case TavernGoldChanged x: info.Count = x.Total; break;
            case GameFinished x: info.WinnerId = x.WinnerIds.FirstOrDefault() ?? string.Empty; info.Count = x.WinnerIds.Count; break;
            case CardPlayed x:
                info.ActorId = x.PlayerId; info.CardId = x.CardUid; info.DefId = x.CardId; info.Title = x.Title; info.TargetId = x.TargetId ?? string.Empty; break;
            case ReactionPlayed x:
                info.ActorId = x.PlayerId; info.CardId = x.CardUid; info.DefId = x.CardId; info.Title = x.Title; info.TargetId = x.TargetId ?? string.Empty; break;
            case ReactionRequested x: info.ActorId = x.PlayerId; info.Reason = x.Kind.ToString(); break;
            case ReactionPassed x: info.ActorId = x.PlayerId; break;
            case EffectIgnored x: info.ActorId = x.PlayerId; info.Title = x.Title; break;
            case EffectCancelled x: info.Title = x.Title; break;
            case DrinkPassed x: info.ActorId = x.FromId; info.TargetId = x.ToId; break;
        }
        return info;
    }
}
