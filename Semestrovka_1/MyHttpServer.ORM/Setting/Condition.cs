namespace MiniHttpServer.ORM.Setting;

/// <summary>Одно условие фильтра (колонка, оператор, значение  всегда уходит параметром)</summary>
public sealed record Condition(string Column, FilterOperator Operator, object? Value);