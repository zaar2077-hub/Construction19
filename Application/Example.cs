namespace Construction.Application;

public static class Example
{
    public static void Load(IStore store)
    {
        if (store.Read(db => db.All<Material>().Count + db.All<Site>().Count + db.All<Supplier>().Count +
            db.All<Specialty>().Count + db.All<WorkType>().Count) > 0)
            throw new InvalidOperationException("Пример доступен только для пустой базы.");
        var catalog = new CatalogService(store);
        var people = new PeopleService(store, TimeProvider.System);
        var warehouse = new Warehouse(store, new FifoAllocator());
        var brick = new Material("Кирпич", "шт.");
        var cement = new Material("Цемент", "кг");
        catalog.Add(brick);
        catalog.Add(cement);
        var a = new Supplier("Сибирь", "Новосибирск, ул. Лесная, 1", "Орлов Пётр Иванович",
            "+7 913 000-00-01", "Учебный банк", "40702810000000000001", "5400000004");
        var b = a with { Id = Guid.NewGuid(), Name = "Керамика", Inn = "5400000011", Account = "40702810000000000002" };
        catalog.SupplierCard(a);
        catalog.SupplierCard(b);
        var site = new Site("Школа", "ул. Садовая, 12");
        catalog.SiteCard(site, [new(brick.Id, 5000), new(cement.Id, 250)]);
        catalog.SiteCard(new Site("Гараж", "ул. Полевая, 9"), [new(brick.Id, 800)]);
        var day = DateOnly.FromDateTime(DateTime.Today);
        warehouse.Receive(new(a.Id, day.AddDays(-4)), [new(brick.Id, 300, 18), new(cement.Id, 125.5m, 10)]);
        warehouse.Receive(new(b.Id, day.AddDays(-3)), [new(brick.Id, 900, 20)]);
        warehouse.Order(new(site.Id, day), [new(brick.Id, 400), new(cement.Id, 50)]);
        var skill = new Specialty("Каменщик");
        catalog.Add(skill);
        var extra = new Specialty("Штукатур");
        catalog.Add(extra);
        var worker = new Builder("Соколов Иван Олегович", "М", new(1990, 3, 5), "ул. Мира, 2", 12);
        var second = worker with { Id = Guid.NewGuid(), Name = "Котов Павел Андреевич", Years = 4 };
        people.Worker(worker, [skill.Id, extra.Id]);
        people.Worker(second, [skill.Id]);
        var team = new Brigade("Бригада № 1", worker.Id);
        people.Team(team, [worker.Id, second.Id]);
        var work = new WorkType("Кладка", "м³");
        catalog.Add(work);
        people.Report(new(site.Id, team.Id, day), [new(work.Id, 2.5m)]);
    }
}
