namespace Construction.Tests;

public sealed class CatalogTests : DatabaseTest
{
    [Theory]
    [InlineData("5400000009")]
    [InlineData("540000000010")]
    [InlineData("540000000001")]
    [InlineData("540000000")]
    [InlineData("540000000X")]
    [InlineData("0000000000")]
    public void InvalidInn(string inn)
    {
        var error = Assert.Throws<ArgumentException>(() => Catalog.SupplierCard(Supplier with { Inn = inn }));
        Assert.Contains("ИНН", error.Message);
    }

    [Theory]
    [InlineData("+7 (913) 123-45-67")]
    [InlineData("89131234567")]
    public void AcceptsTwelveDigitInnAndPhone(string phone)
    {
        var card = Supplier with { Inn = "540000000000", Phone = phone };
        Catalog.SupplierCard(card);
        Assert.Contains(card, All<Supplier>());
    }

    [Theory]
    [InlineData("+7(9131234567")]
    [InlineData("89991234567abc")]
    [InlineData("1234567")]
    public void InvalidPhone(string phone) =>
        Assert.Throws<ArgumentException>(() => Catalog.SupplierCard(Supplier with { Phone = phone }));

    [Theory]
    [InlineData("1234567890123456789")]
    [InlineData("1234567890123456789a")]
    public void InvalidAccount(string account) =>
        Assert.Throws<ArgumentException>(() => Catalog.SupplierCard(Supplier with { Account = account }));

    [Fact]
    public void DirectorWithDigits() =>
        Assert.Throws<ArgumentException>(() => Catalog.SupplierCard(Supplier with { Director = "Иванов 2" }));

    [Fact]
    public void DuplicateMaterial()
    {
        Catalog.Add(new Material("Красный кирпич", "шт"));
        Assert.Throws<ArgumentException>(() => Catalog.Add(new Material(" красный   КИРПИЧ ", "шт")));
    }
}
