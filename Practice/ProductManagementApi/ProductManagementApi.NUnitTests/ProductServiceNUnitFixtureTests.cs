
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using ProductManagementApi.Models;
using ProductManagementApi.Services;

namespace ProductManagementApi.NUnitTests;

[TestFixture]
public class ProductServiceNUnitFixtureTests
{
    private TestDatabaseForNUnit _database = null!;
    private ProductService _service = null!;


    //fixture level sharing of database, service using OneTimeSetup in NUnit
    // Runs once before all tests in this fixture.
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _database = new TestDatabaseForNUnit();

        var logger = new Mock<ILogger<ProductService>>();

        _service = new ProductService(
            _database.Context,
            logger.Object);
    }

    [Test]
    public async Task GetByIdAsync_ReturnsProduct_WhenProductExists()
    {
        var product = new Product
        {
            ProductName = "Laptop",
            Price = 1000,
            StockLevel = 10
        };

        _database.Context.Products.Add(product);
        await _database.Context.SaveChangesAsync();

        var result = await _service.GetByIdAsync(product.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.ProductName, Is.EqualTo("Laptop"));
    }

    [Test]
    public async Task GetAllAsync_ReturnsProducts()
    {
        _database.Context.Products.Add(new Product
        {
            ProductName = "Mouse",
            Price = 50,
            StockLevel = 20
        });

        await _database.Context.SaveChangesAsync();

        var result = await _service.GetAllAsync(
            null, null, false, 1, 10);

        Assert.That(result.Items.Count, Is.EqualTo(1));
    }

    // Runs once after all tests in this fixture.
    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _database.Dispose();
    }
}
