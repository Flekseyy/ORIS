using RedDragonGame.Core.Enum_s;

namespace RedDragonGame.Core.Record_s;
/// <summary>
/// Описание персонажа
/// </summary>
/// <param name="Id">Id</param>
/// <param name="Name">Имя</param>
/// <param name="Description">описнание</param>
/// <param name="PortraitKey">путь к портрету</param>
/// <param name="StartFortitude">Стойкость</param>
/// <param name="StartAlcohol">опьянение</param>
/// <param name="StartGold">количество денег при старте</param>
public sealed record CharacterInfo(CharacterId Id, string Name, string Description, string PortraitKey, 
    int StartFortitude = 20, int StartAlcohol = 0, int StartGold = 10);