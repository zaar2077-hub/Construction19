using static Construction.Application.Rules;

namespace Construction.Application;

internal static class DocumentValidator
{
    public static void Date(DateOnly date, TimeProvider clock, string field) =>
        Require(date <= DateOnly.FromDateTime(clock.GetLocalNow().DateTime),
            $"{field} не может быть позже сегодняшнего дня.");

    public static void Price(decimal price)
    {
        Require(price is > 0 and <= 1000000000000m, "Укажите положительную закупочную цену не более 10¹².");
        Require(decimal.Round(price, 2) == price, "В закупочной цене допускается до двух знаков после запятой.");
    }

    public static void Positions<T>(IReadModel db, IReadOnlyList<Position> rows) where T : Entity
    {
        Require(rows.Count > 0, "Добавьте хотя бы одну позицию.");
        Require(rows.DistinctBy(x => x.ItemId).Count() == rows.Count, "Объедините повторяющиеся позиции.");
        foreach (var row in rows)
        {
            var item = db.Get<T>(row.ItemId);
            Require(row.Amount is > 0 and <= 1000000000000m, "Количество или объём должны быть больше нуля и не превышать 10¹².");
            if (item is Material material &&
                material.Unit.Trim().TrimEnd('.').ToLowerInvariant() is "шт" or "штука" or "штуки" or "штук")
                Require(decimal.IsInteger(row.Amount), $"Укажите целое количество материала «{material.Name}» в штуках.");
        }
    }
}
