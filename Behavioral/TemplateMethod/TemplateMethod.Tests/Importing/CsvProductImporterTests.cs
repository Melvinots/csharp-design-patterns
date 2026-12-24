using TemplateMethod.Importing;
using TemplateMethod.Products;
using TemplateMethod.Tests.Fakes;

namespace TemplateMethod.Tests.Importing;

public sealed class CsvProductImporterTests
{
    private readonly ProductCatalog _catalog = new();
    private readonly CsvProductImporter _importer;

    public CsvProductImporterTests() => _importer = new CsvProductImporter(_catalog);

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")] // files made on Windows
    public void ReadsProducts_AndIgnoresSpacesAndEmptyLines(string newLine)
    {
        var result = _importer.Import(string.Join(newLine, "SKU,Name,Price", "", " TS-1 , T-Shirt , 499.50 ", "SO-1,Socks,99", ""));

        Assert.Empty(result.Rejected);
        Assert.Equal([new Product("SO-1", "Socks", 99m), new Product("TS-1", "T-Shirt", 499.50m)], _catalog.Products);
    }

    [Fact]
    public void ReadsADecimalPoint_WhateverTheServerCulture()
    {
        using var culture = CultureScope.CommaDecimal();

        _importer.Import("sku,name,price\nTS-1,T-Shirt,499.50");

        Assert.Equal(499.50m, Assert.Single(_catalog.Products).Price);
    }

    [Theory]
    [InlineData("TS-1,T-Shirt,cheap")]
    [InlineData("TS-1,T-Shirt")]
    [InlineData("TS-1,T-Shirt, blue,499.50")] // a comma in the name must not shift the price
    [InlineData("TS-1,T-Shirt,5,99")]         // nor may a decimal comma turn 5.99 into 5
    [InlineData("TS-1")]
    public void UnreadableLine_IsRejected(string line)
    {
        var result = _importer.Import($"sku,name,price\n{line}");

        Assert.Single(result.Rejected);
        Assert.Empty(_catalog.Products);
    }

    [Fact]
    public void MissingHeader_Throws()
    {
        Assert.Throws<FormatException>(() => _importer.Import("TS-1,T-Shirt,499.50"));
    }
}
