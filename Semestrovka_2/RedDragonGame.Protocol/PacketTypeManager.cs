
using RedDragonGame.Protocol.Messages;

namespace RedDragonGame.Protocol
{
     /// <summary>
    /// Сопоставляет типы сетевых пакетов с классами сообщений.
    /// </summary>
    public static class PacketTypeManager
    {
        /// <summary>
        /// Тип пакета -> тип класса сообщения.
        /// </summary>
        private static readonly Dictionary<PacketType, Type> MessageTypes = new()
        {
            // Клиент -> сервер
            [PacketType.KeyExchange] = typeof(KeyExchangeMessage),
            [PacketType.Join] = typeof(JoinMessage),
            [PacketType.Ready] = typeof(ReadyMessage),
            [PacketType.Discard] = typeof(DiscardMessage),
            [PacketType.PlayCard] = typeof(PlayCardMessage),
            [PacketType.Respond] = typeof(RespondMessage),
            [PacketType.OrderDrink] = typeof(OrderDrinkMessage),
            [PacketType.Skip] = typeof(SkipMessage),
            [PacketType.Drink] = typeof(DrinkMessage),
            [PacketType.ChooseCharacter] = typeof(ChooseCharacterMessage),

            // Сервер -> клиент
            [PacketType.Welcome] = typeof(WelcomeMessage),
            [PacketType.Lobby] = typeof(LobbyMessage),
            [PacketType.GameStarted] = typeof(GameStartedMessage),
            [PacketType.Hand] = typeof(HandMessage),
            [PacketType.Snapshot] = typeof(SnapshotMessage),
            [PacketType.Events] = typeof(EventsMessage),
            [PacketType.Error] = typeof(ErrorMessage),
            [PacketType.GameOver] = typeof(GameOverMessage),
            [PacketType.Characters] = typeof(CharactersMessage),
            [PacketType.Prompt] = typeof(PromptMessage)
        };

        /// <summary>
        /// Тип класса сообщения -> тип пакета.
        /// </summary>
        private static readonly Dictionary<Type, PacketType> PacketTypes =
            MessageTypes.ToDictionary(
                pair => pair.Value,
                pair => pair.Key
            );

        /// <summary>
        /// Возвращает класс сообщения по типу пакета.
        /// </summary>
        public static Type GetMessageType(PacketType type)
        {
            if (!MessageTypes.TryGetValue(type, out Type? messageType))
            {
                throw new InvalidOperationException(
                    $"Неизвестный тип пакета: {type}"
                );
            }

            return messageType;
        }

        /// <summary>
        /// Возвращает тип пакета по классу сообщения.
        /// </summary>
        public static PacketType GetPacketType(Type messageType)
        {
            ArgumentNullException.ThrowIfNull(messageType);

            if (!PacketTypes.TryGetValue(messageType, out PacketType packetType))
            {
                throw new InvalidOperationException(
                    $"Класс {messageType.Name} не зарегистрирован в PacketTypeManager"
                );
            }

            return packetType;
        }
    }
}


