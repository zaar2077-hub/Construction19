using static Construction.Application.Rules;
namespace Construction.Application;

public sealed class Warehouse(IStore store, IStockAllocator allocator, TimeProvider? clock = null)
{
    public void Receive(Delivery delivery, IReadOnlyList<Position> rows) => store.Write(db =>
    {
        DocumentValidator.Date(delivery.Date, clock ?? TimeProvider.System, "Дата поставки");
        db.Get<Supplier>(delivery.SupplierId);
        DocumentValidator.Positions<Material>(db, rows);
        Require(!db.All<Delivery>().Any(x => x.Id == delivery.Id), "Документ уже зарегистрирован.");
        db.Save(delivery);
        foreach (var row in rows)
        {
            DocumentValidator.Price(row.Price);
            db.Save(new Lot(delivery.Id, row.ItemId, row.Price, row.Amount));
        }
    });

    public void Order(Request request, IReadOnlyList<Position> rows) => store.Write(db =>
    {
        db.Get<Site>(request.SiteId);
        Require(request.State == Status.Новая, "Создать можно только новую заявку.");
        DocumentValidator.Positions<Material>(db, rows);
        Require(!db.All<Request>().Any(x => x.Id == request.Id), "Документ уже зарегистрирован.");
        db.Save(request);
        foreach (var row in rows) db.Save(new RequestLine(request.Id, row.ItemId, row.Amount));
    });

    public void Transition(Guid id, Status target) => store.Write(db =>
    {
        var request = db.Get<Request>(id).Change(target);
        if (target == Status.Выдана)
        {
            var lines = db.All<RequestLine>().Where(l => l.RequestId == id);
            try
            {
                foreach (var issue in allocator.Allocate(lines, Reports.Stock(db))) db.Save(issue);
            }
            catch (ShortageException ex)
            {
                var m = db.Get<Material>(ex.MaterialId);
                throw new InvalidOperationException($"Не хватает {ex.Missing} {m.Unit} материала «{m.Name}». Ничего не списано.", ex);
            }
        }
        db.Save(request);
    });
}
