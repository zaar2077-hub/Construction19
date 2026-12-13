namespace Construction.Desktop;

internal sealed partial class Presenter
{
    private Option[] Options<T>(Func<T, string> caption) where T : Entity =>
        store.Read(db => db.All<T>().Select(x => new Option(x.Id, caption(x))).OrderBy(x => x.Caption).ToArray());

    private T? Current<T>(Guid? id) where T : Entity => id.HasValue ? store.Read(db => db.Get<T>(id.Value)) : null;
    private Option[] Materials() => Options<Material>(m => $"{m.Name}, {m.Unit}");
    private Option[] Objects() => Options<Site>(s => $"{s.Name} · {s.Address}");
    private void Change(Status state) => warehouse.Transition(view.Selected, state);

    private static void Simple(string title, Action<string, string> submit)
    {
        using var form = new Editor(title);
        var name = form.Line("Название");
        var unit = form.Line("Единица измерения");
        form.Run(() => submit(name(), unit()));
    }

    private void Skill()
    {
        using var form = new Editor("Специальность");
        var name = form.Line("Название");
        form.Run(() => catalog.Add(new Specialty(name())));
    }

    private void SupplierForm(Guid? id)
    {
        var s = Current<Supplier>(id);
        using var form = new Editor("Карточка поставщика");
        var name = form.Line("Название", s?.Name ?? "");
        var address = form.Line("Адрес", s?.Address ?? "");
        var director = form.Line("ФИО руководителя", s?.Director ?? "");
        var phone = form.Line("Телефон руководителя", s?.Phone ?? "");
        var bank = form.Line("Банк", s?.Bank ?? "");
        var account = form.Line("Расчётный счёт · 20 цифр", s?.Account ?? "");
        var inn = form.Line("ИНН · 10 или 12 цифр", s?.Inn ?? "");
        form.Run(() => catalog.SupplierCard(new Supplier(name(), address(), director(), phone(), bank(), account(), inn())
            { Id = id ?? Guid.NewGuid() }));
    }

    private void SiteForm(Guid? id)
    {
        var s = Current<Site>(id);
        using var form = new Editor("Объект и смета");
        var name = form.Line("Название", s?.Name ?? "");
        var address = form.Line("Адрес", s?.Address ?? "");
        var rows = form.Lines(Materials(), initial: store.Read(db => db.All<Estimate>().Where(e => e.SiteId == id).ToArray()));
        form.Run(() => catalog.SiteCard(new Site(name(), address()) { Id = id ?? Guid.NewGuid() }, rows()));
    }

    private void Receive()
    {
        using var form = new Editor("Поступление на склад");
        var supplier = form.Pick("Поставщики", Options<Supplier>(s => $"{s.Name} · {s.Inn}"));
        var date = form.Day("Дата поставки");
        var rows = form.Lines(Materials(), prices: true);
        form.Run(() => warehouse.Receive(new(supplier(), date()), rows()));
    }

    private void Order()
    {
        using var form = new Editor("Заявка на материалы");
        var site = form.Pick("Объекты и сметы", Objects());
        var date = form.Day("Дата заявки");
        var rows = form.Lines(Materials());
        form.Run(() => warehouse.Order(new(site(), date()), rows()));
    }

    private void Worker(Guid? id)
    {
        var b = Current<Builder>(id);
        using var form = new Editor("Карточка строителя");
        var name = form.Line("ФИО", b?.Name ?? "");
        var gender = form.Gender(b?.Gender);
        var birth = form.Day("Дата рождения", b?.Birth ?? new DateOnly(1990, 1, 1));
        var address = form.Line("Адрес проживания", b?.Address ?? "");
        var years = form.Years(b?.Years ?? 0);
        var skills = form.Many("Специальности", Options<Specialty>(s => s.Name),
            store.Read(db => db.All<Qualification>().Where(x => x.BuilderId == id).Select(x => x.SpecialtyId).ToArray()));
        form.Run(() => people.Worker(new Builder(name(), gender(), birth(), address(), years())
            { Id = id ?? Guid.NewGuid() }, skills()));
    }

    private void Team(Guid? id)
    {
        var b = Current<Brigade>(id);
        using var form = new Editor("Состав бригады");
        var name = form.Line("Название", b?.Name ?? "");
        var workers = Options<Builder>(x => $"{x.Name} · {x.Birth}");
        var members = form.Many("Строители", workers, store.Read(db => db.All<Member>()
            .Where(x => x.BrigadeId == id).Select(x => x.BuilderId).ToArray()));
        var leader = form.Pick("Бригадир", workers, b?.LeaderId);
        form.Run(() => people.Team(new Brigade(name(), leader()) { Id = id ?? Guid.NewGuid() }, members()));
    }

    private void Report()
    {
        using var form = new Editor("Выполненные работы");
        var site = form.Pick("Объекты и сметы", Objects());
        var team = form.Pick("Бригады", Options<Brigade>(b => b.Name));
        var date = form.Day("Дата выполнения");
        var rows = form.Lines(Options<WorkType>(w => $"{w.Name}, {w.Unit}"), work: true);
        form.Run(() => people.Report(new(site(), team(), date()), rows()));
    }
}
