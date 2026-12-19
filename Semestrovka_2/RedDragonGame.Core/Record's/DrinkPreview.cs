namespace RedDragonGame.Core.Record_s;


/// <summary>Открытая выпивка - видит только пьющий.</summary>
public sealed record DrinkPreview(string Title, int Alcohol, int FortitudeDelta);