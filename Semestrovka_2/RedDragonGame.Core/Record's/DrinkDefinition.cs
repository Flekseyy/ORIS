using RedDragonGame.Core.Enum_s;

namespace RedDragonGame.Core.Record_s;
/// <summary>
/// Описание напитка
/// </summary>
public sealed record DrinkDefinition(
    string Id, string Title, DrinkEffect Effect, int Alcohol, int FortitudeDelta, bool Chaser, string Text, int Copies)
{
    public bool IsBinge => Effect != DrinkEffect.Normal;
}