using static Construction.Application.Rules;
namespace Construction.Application;

public sealed class CatalogService(IStore store)
{
    private void Register<T>(T item, Func<T, string> name, string unit = "-") where T : Entity
    {
        Text(name(item), unit);
        store.Write(db =>
        {
            Require(!db.All<T>().Any(x => string.Equals(name(x).Trim(), name(item).Trim(),
                StringComparison.OrdinalIgnoreCase)), "Такое название уже есть в справочнике.");
            db.Save(item);
        });
    }

    public void Add(Material item) => Register(item, x => x.Name, item.Unit);
    public void Add(WorkType item) => Register(item, x => x.Name, item.Unit);
    public void Add(Specialty item) => Register(item, x => x.Name);

    public void SupplierCard(Supplier s)
    {
        Text(s.Name, s.Address, s.Director, s.Phone, s.Bank, s.Account, s.Inn);
        Require(s.Inn.Length is 10 or 12 && s.Inn.All(char.IsAsciiDigit), "ИНН должен содержать 10 или 12 цифр.");
        Require(s.Account.Length == 20 && s.Account.All(char.IsAsciiDigit), "Расчётный счёт должен содержать 20 цифр.");
        Require(s.Phone.Count(char.IsAsciiDigit) >= 7, "Проверьте телефон руководителя.");
        store.Write(db =>
        {
            Require(!db.All<Supplier>().Any(x => x.Id != s.Id && x.Inn == s.Inn), "ИНН уже зарегистрирован.");
            db.Save(s);
        });
    }

    public void SiteCard(Site site, IReadOnlyList<Position> rows) => store.Write(db =>
    {
        Text(site.Name, site.Address);
        Positions<Material>(db, rows);
        db.Save(site);
        var old = db.All<Estimate>().Where(e => e.SiteId == site.Id).ToDictionary(e => e.MaterialId);
        foreach (var row in rows)
        {
            db.Save(old.Remove(row.ItemId, out var item) ? item with { Quantity = row.Amount }
                : new Estimate(site.Id, row.ItemId, row.Amount));
        }
        foreach (var item in old.Values) db.Remove(item);
    });
}
