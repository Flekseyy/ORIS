using RedDragonGame.Protocol.DTO_s;
using RedDragonGame.Protocol.Serializate;

namespace RedDragonGame.Protocol.Messages;

/// <summary>
/// Личное сообщение игроку: какими картами он может ответить сейчас
/// и (только пьющему) какая выпивка открыта.
/// </summary>
public sealed class PromptMessage
{
    [FieldAndProp(1)] public List<ReactionOptionInfo> Options { get; set; } = [];
    [FieldAndProp(2)] public bool HasDrink { get; set; }
    [FieldAndProp(3)] public string DrinkTitle { get; set; } = string.Empty;
    [FieldAndProp(4)] public int DrinkAlcohol { get; set; }
    [FieldAndProp(5)] public int DrinkFortitude { get; set; }
}
