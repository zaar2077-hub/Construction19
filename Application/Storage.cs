global using Construction.Domain;
namespace Construction.Application;

public interface IReadModel
{
    IReadOnlyList<T> All<T>() where T : Entity;
    T Get<T>(Guid id) where T : Entity;
}

public interface IRepository : IReadModel
{
    void Save<T>(T entity) where T : Entity;
    void Remove<T>(T entity) where T : Entity;
}

public interface IStore
{
    T Read<T>(Func<IReadModel, T> query);
    void Write(Action<IRepository> command);
}

public sealed record Position(Guid ItemId, decimal Amount, decimal Price = 0);

internal static class Rules
{
    public static void Require(bool condition, string message)
    {
        if (!condition) throw new ArgumentException(message);
    }

    public static void Text(params string[] fields) =>
        Require(fields.All(s => !string.IsNullOrWhiteSpace(s)), "Заполните все поля.");

    public static void Positions<T>(IReadModel db, IReadOnlyList<Position> rows) where T : Entity
    {
        Require(rows.Count > 0, "Добавьте хотя бы одну позицию.");
        Require(rows.DistinctBy(x => x.ItemId).Count() == rows.Count, "Объедините повторяющиеся позиции.");
        foreach (var row in rows)
        {
            db.Get<T>(row.ItemId);
            Require(row.Amount is > 0 and <= 1000000000000m, "Количество или объём должны быть больше нуля и не превышать 10¹².");
        }
    }

    public static void Links<T>(IRepository db, IEnumerable<T> old, IEnumerable<T> current,
        Func<T, Guid> key) where T : Entity
    {
        var before = old.ToDictionary(key);
        var after = current.ToDictionary(key);
        foreach (var id in before.Keys.Except(after.Keys)) db.Remove(before[id]);
        foreach (var id in after.Keys.Except(before.Keys)) db.Save(after[id]);
    }
}
