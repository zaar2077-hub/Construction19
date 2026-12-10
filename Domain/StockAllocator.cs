namespace Construction.Domain;

public sealed record Balance(Lot Lot, Delivery Delivery, decimal Remaining);

public interface IStockAllocator
{
    IReadOnlyList<Issue> Allocate(IEnumerable<RequestLine> lines, IEnumerable<Balance> stock);
}

public sealed class FifoAllocator : IStockAllocator
{
    // One line per material. Construct the entire plan before persisting any issues.
    public IReadOnlyList<Issue> Allocate(IEnumerable<RequestLine> lines, IEnumerable<Balance> stock)
    {
        var batches = stock.OrderBy(b => b.Delivery.Date).ThenBy(b => b.Lot.Id)
            .ToLookup(b => b.Lot.MaterialId);
        var plan = new List<Issue>();
        var seen = new HashSet<Guid>();
        foreach (var line in lines)
        {
            if (line.Quantity <= 0 || !seen.Add(line.MaterialId))
                throw new ArgumentException("Проверьте количество и повторы в заявке.");
            var need = line.Quantity;
            foreach (var batch in batches[line.MaterialId])
            {
                if (batch.Remaining <= 0) continue;
                var take = Math.Min(need, batch.Remaining);
                plan.Add(new Issue(line.RequestId, batch.Lot.Id, take));
                need -= take;
                if (need == 0) break;
            }
            if (need > 0) throw new ShortageException(line.MaterialId, need);
        }
        return plan;
    }
}

public sealed class ShortageException(Guid materialId, decimal missing)
    : InvalidOperationException("Недостаточно материала на складе.")
{
    public Guid MaterialId => materialId;
    public decimal Missing => missing;
}
