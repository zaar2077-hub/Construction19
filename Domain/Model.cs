namespace Construction.Domain;

public abstract record Entity
{
    public Guid Id { get; init; } = Guid.NewGuid();
}

public sealed record Material(string Name, string Unit) : Entity;
public sealed record Supplier(string Name, string Address, string Director, string Phone,
    string Bank, string Account, string Inn) : Entity;
public sealed record Site(string Name, string Address) : Entity;
public sealed record Estimate(Guid SiteId, Guid MaterialId, decimal Quantity) : Entity;
public sealed record Builder(string Name, string Gender, DateOnly Birth, string Address, int Years) : Entity;
public sealed record Specialty(string Name) : Entity;
public sealed record Qualification(Guid BuilderId, Guid SpecialtyId) : Entity;
public sealed record Brigade(string Name, Guid LeaderId) : Entity;
public sealed record Member(Guid BrigadeId, Guid BuilderId) : Entity;
public sealed record WorkType(string Name, string Unit) : Entity;
public sealed record WorkReport(Guid SiteId, Guid BrigadeId, DateOnly Date) : Entity;
public sealed record WorkLine(Guid WorkReportId, Guid WorkTypeId, decimal Volume) : Entity;
public sealed record Delivery(Guid SupplierId, DateOnly Date) : Entity;
public sealed record Lot(Guid DeliveryId, Guid MaterialId, decimal Price, decimal Quantity) : Entity;
public sealed record RequestLine(Guid RequestId, Guid MaterialId, decimal Quantity) : Entity;
public sealed record Issue(Guid RequestId, Guid LotId, decimal Quantity) : Entity;

public enum Status { Новая, Утверждена, Выдана, Отменена }

public sealed record Request(Guid SiteId, DateOnly Date, Status State = Status.Новая) : Entity
{
    public Request Change(Status next) => (State, next) switch
    {
        (Status.Новая, Status.Утверждена or Status.Отменена) or
        (Status.Утверждена, Status.Выдана or Status.Отменена) => this with { State = next },
        _ => throw new InvalidOperationException($"Заявка уже имеет статус «{State}». Переход в «{next}» невозможен.")
    };
}
