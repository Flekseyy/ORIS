namespace RedDragonGame.Core.Record_s;
/// <summary>
/// Конкретная копия  напитка с уникальным номером Uid
/// </summary>
public sealed record DrinkInstance(int Uid, DrinkDefinition Def);