namespace Construction.Tests;

public sealed class WarehouseTests : DatabaseTest
{
    private void Receive(decimal quantity, decimal price) =>
        Warehouse.Receive(new(Supplier.Id, Today), [new(Brick.Id, quantity, price)]);

    private Request Approve(params Position[] rows)
    {
        var request = new Request(Order.SiteId, Today);
        Warehouse.Order(request, rows);
        Warehouse.Transition(request.Id, Status.Утверждена);
        return request;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.234)]
    public void InvalidPrice(double price)
    {
        Assert.Throws<ArgumentException>(() => Receive(1, (decimal)price));
        Assert.Equal(2, All<Delivery>().Count);
    }

    [Fact]
    public void FutureDelivery() =>
        Assert.Throws<ArgumentException>(() => Warehouse.Receive(new(Supplier.Id, Today.AddDays(1)), [new(Brick.Id, 1, 1)]));

    [Fact]
    public void FractionalDelivery() => Assert.Throws<ArgumentException>(() => Receive(1.5m, 1));

    [Fact]
    public void FractionalEstimate() =>
        Assert.Throws<ArgumentException>(() => Catalog.SiteCard(All<Site>().First(), [new(Brick.Id, 1.5m)]));

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(0.5)]
    public void InvalidRequestAmount(double quantity) =>
        Assert.Throws<ArgumentException>(() => Warehouse.Order(new(Order.SiteId, Today), [new(Brick.Id, (decimal)quantity)]));

    [Fact]
    public void ThreeLotsInFifoOrder()
    {
        Receive(200, 21.99m);
        var request = Approve(new Position(Brick.Id, 1300));
        Warehouse.Transition(request.Id, Status.Выдана);
        var stock = Store.Read(Reports.Stock).Where(b => b.Lot.MaterialId == Brick.Id)
            .OrderBy(b => b.Delivery.Date).Select(b => b.Remaining);
        Assert.Equal(new decimal[] { 0, 0, 100 }, stock);
    }

    [Fact]
    public void CanIssueEntireStock()
    {
        var request = Approve(new Position(Brick.Id, 1200));
        Warehouse.Transition(request.Id, Status.Выдана);
        Assert.All(Store.Read(Reports.Stock).Where(b => b.Lot.MaterialId == Brick.Id), b => Assert.Equal(0m, b.Remaining));
    }

    [Fact]
    public void ShortageRollsBackAllLines()
    {
        var cement = All<Material>().Single(m => m.Unit == "кг");
        var request = Approve(new(Brick.Id, 10), new(cement.Id, 126));
        Assert.Throws<InvalidOperationException>(() => Warehouse.Transition(request.Id, Status.Выдана));
        Assert.Empty(All<Issue>());
        Assert.Equal(Status.Утверждена, Store.Read(db => db.Get<Request>(request.Id).State));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CancelBeforeIssue(bool approve)
    {
        if (approve) Warehouse.Transition(Order.Id, Status.Утверждена);
        Warehouse.Transition(Order.Id, Status.Отменена);
        Assert.Equal(Status.Отменена, All<Request>().Single().State);
        Assert.Throws<InvalidOperationException>(() => Warehouse.Transition(Order.Id, Status.Выдана));
        Assert.Empty(All<Issue>());
    }

    [Fact]
    public void CannotApproveTwice()
    {
        Warehouse.Transition(Order.Id, Status.Утверждена);
        Assert.Throws<InvalidOperationException>(() => Warehouse.Transition(Order.Id, Status.Утверждена));
    }

    [Fact]
    public void CannotCancelIssuedOrder()
    {
        Warehouse.Transition(Order.Id, Status.Утверждена);
        Warehouse.Transition(Order.Id, Status.Выдана);
        Assert.Throws<InvalidOperationException>(() => Warehouse.Transition(Order.Id, Status.Отменена));
    }

    [Theory]
    [InlineData(400, 0)]
    [InlineData(350, 50)]
    public void RevisedEstimateIsLocalToSite(int plan, int excess)
    {
        var site = Store.Read(db => db.Get<Site>(Order.SiteId));
        Warehouse.Transition(Order.Id, Status.Утверждена);
        Warehouse.Transition(Order.Id, Status.Выдана);
        Catalog.SiteCard(site, [new(Brick.Id, plan)]);
        var current = Store.Read(db => Reports.BySite(db, site.Id)).Single(c => c.Material.Id == Brick.Id);
        Assert.Equal(0m, current.Required);
        Assert.Equal((decimal)excess, current.Excess);
        var other = All<Site>().Single(s => s.Id != site.Id);
        Assert.Equal(800m, Store.Read(db => Reports.BySite(db, other.Id)).Single().Required);
    }
}
