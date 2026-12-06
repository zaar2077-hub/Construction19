using System.Data;
namespace Construction.Desktop;

internal sealed partial class Presenter
{
    private readonly IMainView view;
    private readonly IStore store;
    private readonly CatalogService catalog;
    private readonly PeopleService people;
    private readonly Warehouse warehouse;
    public Dictionary<string, Action> Sections { get; } = new();

    public Presenter(IMainView view, IStore store, CatalogService catalog, PeopleService people, Warehouse warehouse)
    {
        this.view = view;
        this.store = store;
        this.catalog = catalog;
        this.people = people;
        this.warehouse = warehouse;
        Section("Объекты и сметы", Sites, ("Добавить", () => SiteForm(null)), ("Изменить", () => SiteForm(view.Selected)),
            ("Загрузить пример", () => Example.Load(store)));
        Section("Материалы", db => Table("Материал|Ед. изм.", db.All<Material>(), x => [x.Id, x.Name, x.Unit]),
            ("Добавить", () => Simple("Материал", (n, u) => catalog.Add(new Material(n, u)))));
        Section("Поставщики", db => Table("Название|ИНН|Адрес|Руководитель|Телефон|Банк|Расчётный счёт",
            db.All<Supplier>(), s => [s.Id, s.Name, s.Inn, s.Address, s.Director, s.Phone, s.Bank, s.Account]),
            ("Добавить", () => SupplierForm(null)), ("Изменить", () => SupplierForm(view.Selected)));
        Section("Поставки", Deliveries, ("Новая поставка", Receive));
        Section("Склад", Stock);
        Section("Заявки", Requests, ("Создать", Order), ("Утвердить", () => Change(Status.Утверждена)),
            ("Выдать", () => Change(Status.Выдана)), ("Отменить", () => Change(Status.Отменена)));
        Section("Выдачи", Issues);
        Section("Исполнение смет", CoverageTable);
        Section("Специальности", db => Table("Специальность", db.All<Specialty>(), x => [x.Id, x.Name]),
            ("Добавить", Skill));
        Section("Строители", Workers, ("Добавить", () => Worker(null)), ("Изменить", () => Worker(view.Selected)));
        Section("Бригады", Teams, ("Создать", () => Team(null)), ("Изменить", () => Team(view.Selected)));
        Section("Виды работ", db => Table("Вид работы|Ед. изм.", db.All<WorkType>(), x => [x.Id, x.Name, x.Unit]),
            ("Добавить", () => Simple("Вид работы", (n, u) => catalog.Add(new WorkType(n, u)))));
        Section("Журнал работ", Journal, ("Записать работы", Report));
    }

    private void Section(string name, Func<IReadModel, DataTable> query, params (string Title, Action Run)[] actions)
    {
        void Refresh()
        {
            var commands = actions.Select(a => new Command(a.Title, () => { a.Run(); Refresh(); }))
                .Append(new Command("Обновить", Refresh)).ToArray();
            view.Display(store.Read(query), commands);
        }
        Sections.Add(name, Refresh);
    }

    private static DataTable Table<T>(string headings, IEnumerable<T> items, Func<T, object[]> project)
    {
        var data = new DataTable();
        data.Columns.Add("Id", typeof(Guid));
        foreach (var header in headings.Split('|')) data.Columns.Add(header, typeof(object));
        foreach (var item in items) data.Rows.Add(project(item));
        return data;
    }

    private static string SiteName(IReadModel db, Guid id)
    {
        var s = db.Get<Site>(id);
        return $"{s.Name} · {s.Address}";
    }

    private static string Code(Guid id) => id.ToString("N")[..8];
    private static DataTable Sites(IReadModel db)
    {
        var rows = db.All<Estimate>();
        return Table("Объект|Адрес|Материал|Ед. изм.|По смете", rows.OrderBy(x => SiteName(db, x.SiteId)), x =>
        {
            var s = db.Get<Site>(x.SiteId);
            var m = db.Get<Material>(x.MaterialId);
            return [s.Id, s.Name, s.Address, m.Name, m.Unit, x.Quantity];
        });
    }

    private static DataTable Deliveries(IReadModel db) =>
        Table("Поставка|Дата|Поставщик|Материал|Ед. изм.|Количество|Цена, ₽|Сумма, ₽",
            db.All<Lot>().OrderByDescending(l => db.Get<Delivery>(l.DeliveryId).Date).ThenBy(l => l.DeliveryId), l =>
            {
                var d = db.Get<Delivery>(l.DeliveryId);
                var m = db.Get<Material>(l.MaterialId);
                return [d.Id, Code(d.Id), d.Date, db.Get<Supplier>(d.SupplierId).Name, m.Name, m.Unit,
                    l.Quantity, l.Price, l.Price * l.Quantity];
            });

    private static DataTable Stock(IReadModel db) =>
        Table("Материал|Ед. изм.|Поставщик|ИНН|Поступило|Выдано|Остаток",
            Reports.Stock(db).GroupBy(x => (x.Lot.MaterialId, x.Delivery.SupplierId)), group =>
            {
                var m = db.Get<Material>(group.Key.MaterialId);
                var s = db.Get<Supplier>(group.Key.SupplierId);
                var total = group.Sum(x => x.Lot.Quantity);
                var left = group.Sum(x => x.Remaining);
                return [m.Id, m.Name, m.Unit, s.Name, s.Inn, total, total - left, left];
            });

    private static DataTable Requests(IReadModel db)
    {
        var lines = db.All<RequestLine>().ToLookup(l => l.RequestId);
        string Describe(RequestLine l)
        {
            var m = db.Get<Material>(l.MaterialId);
            return $"{m.Name} — {l.Quantity} {m.Unit}";
        }
        return Table("Заявка|Дата|Статус|Объект|Состав заявки", db.All<Request>().OrderByDescending(x => x.Date),
            r => [r.Id, Code(r.Id), r.Date, r.State.ToString(), SiteName(db, r.SiteId),
                string.Join(", ", lines[r.Id].Select(Describe))]);
    }

    private static DataTable Issues(IReadModel db) =>
        Table("Заявка|Объект|Материал|Количество|Ед. изм.|Поставка|Поставщик", db.All<Issue>(), x =>
        {
            var lot = db.Get<Lot>(x.LotId);
            var m = db.Get<Material>(lot.MaterialId);
            var d = db.Get<Delivery>(lot.DeliveryId);
            return [x.Id, Code(x.RequestId), SiteName(db, db.Get<Request>(x.RequestId).SiteId),
                m.Name, x.Quantity, m.Unit, Code(d.Id), db.Get<Supplier>(d.SupplierId).Name];
        });

    private static DataTable CoverageTable(IReadModel db) =>
        Table("Объект|Материал|Ед. изм.|Смета|Заявлено|Выдано|Осталось выдать|Сверх сметы",
            db.All<Site>().SelectMany(s => Reports.BySite(db, s.Id).Select(row => (s, row))), x =>
            [x.s.Id, SiteName(db, x.s.Id), x.row.Material.Name, x.row.Material.Unit, x.row.Planned,
                x.row.Ordered, x.row.Issued, x.row.Required, x.row.Excess]);

    private static DataTable Workers(IReadModel db)
    {
        var skills = db.All<Qualification>().ToLookup(x => x.BuilderId);
        return Table("ФИО|Пол|Дата рождения|Адрес|Стаж, лет|Специальности", db.All<Builder>(), b =>
            [b.Id, b.Name, b.Gender, b.Birth, b.Address, b.Years,
                string.Join(", ", skills[b.Id].Select(s => db.Get<Specialty>(s.SpecialtyId).Name))]);
    }

    private static DataTable Teams(IReadModel db)
    {
        var members = db.All<Member>().ToLookup(x => x.BrigadeId);
        return Table("Бригада|Бригадир|Состав", db.All<Brigade>(), b =>
            [b.Id, b.Name, db.Get<Builder>(b.LeaderId).Name,
                string.Join(", ", members[b.Id].Select(m => db.Get<Builder>(m.BuilderId).Name))]);
    }

    private static DataTable Journal(IReadModel db) =>
        Table("Акт|Дата|Объект|Бригада|Вид работы|Объём|Ед. изм.",
            db.All<WorkLine>().OrderByDescending(l => db.Get<WorkReport>(l.WorkReportId).Date), l =>
            {
                var r = db.Get<WorkReport>(l.WorkReportId);
                var w = db.Get<WorkType>(l.WorkTypeId);
                return [r.Id, Code(r.Id), r.Date, SiteName(db, r.SiteId), db.Get<Brigade>(r.BrigadeId).Name,
                    w.Name, l.Volume, w.Unit];
            });
}
