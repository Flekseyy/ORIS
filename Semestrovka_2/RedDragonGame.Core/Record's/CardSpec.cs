namespace RedDragonGame.Core.Record_s;

/// <summary>Карта может иметь несколько режимов ИЛИ): игрок выбирает номер режима при розыгрыше.</summary>
public sealed record CardSpec(IReadOnlyList<EffectSpec> Modes);