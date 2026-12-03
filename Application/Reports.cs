namespace Construction.Application;

public record Coverage(Material Material, decimal Planned, decimal Ordered, decimal Issued)
{
    public decimal Required => Math.Max(0, Planned - Issued);
    public decimal Excess => Math.Max(0, Issued - Planned);
}

public static class Reports
{
    public static Balance[] Stock(IReadModel db)
    {
        var deliveries = db.All<Delivery>().ToDictionary(x => x.Id);
        var issues = db.All<Issue>().ToLookup(x => x.LotId);
        return db.All<Lot>().Select(l => new Balance(l, deliveries[l.DeliveryId],
            l.Quantity - issues[l.Id].Sum(i => i.Quantity))).ToArray();
    }

    public static Coverage[] BySite(IReadModel db, Guid id)
    {
        var plan = db.All<Estimate>().Where(e => e.SiteId == id).ToDictionary(e => e.MaterialId);
        var requests = db.All<Request>().Where(r => r.SiteId == id && r.State != Status.Отменена)
            .ToDictionary(r => r.Id);
        var lines = db.All<RequestLine>().Where(l => requests.ContainsKey(l.RequestId)).ToLookup(l => l.MaterialId);
        return db.All<Material>().Where(m => plan.ContainsKey(m.Id) || lines.Contains(m.Id))
            .Select(m => new Coverage(m, plan.GetValueOrDefault(m.Id)?.Quantity ?? 0,
                lines[m.Id].Sum(l => l.Quantity),
                lines[m.Id].Where(l => requests[l.RequestId].State == Status.Выдана).Sum(l => l.Quantity))).ToArray();
    }
}
