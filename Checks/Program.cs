using Construction.Application;
using Construction.Domain;
using Construction.Infrastructure;

var file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.db");
try
{
    IStore store = new SqliteStore(file);
    Example.Load(store);
    var warehouse = new Warehouse(store, new FifoAllocator());
    var order = store.Read(db => db.All<Request>().Single());
    var brick = store.Read(db => db.All<Material>().Single(m => m.Name == "Кирпич"));
    var cement = store.Read(db => db.All<Material>().Single(m => m.Name == "Цемент"));
    decimal Stock() => store.Read(db => Reports.Stock(db).Where(b => b.Lot.MaterialId == brick.Id).Sum(b => b.Remaining));
    Check(Stock() == 1200, "Две поставки");
    Reject(() => warehouse.Transition(order.Id, Status.Выдана), "Выдача без утверждения");
    warehouse.Transition(order.Id, Status.Утверждена);
    warehouse.Transition(order.Id, Status.Выдана);
    store = new SqliteStore(file);
    Check(Stock() == 800 && store.Read(db => Reports.Stock(db).Single(b => b.Lot.Price == 18).Remaining == 0), "FIFO и повторное открытие");
    Reject(() => warehouse.Transition(order.Id, Status.Выдана), "Повторная выдача");
    var bad = new Request(order.SiteId, order.Date);
    warehouse.Order(bad, [new(brick.Id, 30), new(cement.Id, 1000)]);
    warehouse.Transition(bad.Id, Status.Утверждена);
    Reject(() => warehouse.Transition(bad.Id, Status.Выдана), "Дефицит второй позиции");
    Check(Stock() == 800 && store.Read(db => db.Get<Request>(bad.Id).State == Status.Утверждена), "Атомарность");
    warehouse.Transition(bad.Id, Status.Отменена);
    var report = store.Read(db => Reports.BySite(db, order.SiteId)).Single(c => c.Material == brick);
    Check(report.Required == 4600 && report.Ordered == 400, "Смета без отменённых заявок");
    var people = new PeopleService(store, TimeProvider.System);
    var team = store.Read(db => db.All<Brigade>().Single());
    Reject(() => people.Team(team, []), "Бригадир вне состава");
    people.Team(team, [team.LeaderId]);
    Check(store.Read(db => db.All<Member>().Count == 1 && db.All<WorkLine>().Single().Volume == 2.5m), "Состав и объём");
    var catalog = new CatalogService(store);
    var site = store.Read(db => db.Get<Site>(order.SiteId));
    catalog.SiteCard(site with { Name = "Лицей" }, [new(brick.Id, 320)]);
    Check(store.Read(db => db.Get<Site>(site.Id).Name == "Лицей" &&
        Reports.BySite(db, site.Id).Single(x => x.Material.Id == brick.Id).Excess == 80), "Обновление сметы");
    Reject(() => warehouse.Order(order, [new(brick.Id, 1)]), "Повторная регистрация");
    Reject(() => warehouse.Order(new(site.Id, order.Date), [new(brick.Id, 2), new(brick.Id, 3)]), "Повтор материала");
    var supplier = store.Read(db => db.All<Supplier>().First());
    Reject(() => warehouse.Receive(new(supplier.Id, order.Date), [new(brick.Id, 10, 4), new(cement.Id, 5, -1)]), "Неверная цена");
    Check(Stock() == 800 && store.Read(db => db.All<Delivery>().Count == 2), "Откат поставки");
}
finally
{
    Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    File.Delete(file);
}

static void Check(bool success, string name)
{
    if (!success) throw new Exception(name);
    Console.WriteLine($"OK  {name}");
}

static void Reject(Action action, string name)
{
    try { action(); }
    catch (Exception e) when (e is ArgumentException or InvalidOperationException)
    {
        Console.WriteLine($"OK  {name}: {e.Message}");
        return;
    }
    throw new Exception(name);
}
