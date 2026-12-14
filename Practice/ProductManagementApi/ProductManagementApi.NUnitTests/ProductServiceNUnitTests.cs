using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using ProductManagementApi.Models;
using ProductManagementApi.Services;

namespace ProductManagementApi.NUnitTests;

[TestFixture] //it means test class
public class ProductServiceNUnitTests
{
    [Test]  //this is like [Fact] of xUnit
    public async Task GetByIdAsync_ReturnsProduct_WhenProductExists()
    {
        // Arrange
        using var database = new TestDatabaseForNUnit(); //here using cleans up database context and sqlite connection when test finishes

        var product = new Product
        {
            ProductName = "Laptop",
            Price = 1000,
            StockLevel = 10
        };

        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();

        var logger = new Mock<ILogger<ProductService>>();
        var service = new ProductService(database.Context, logger.Object);

        // Act
        var result = await service.GetByIdAsync(product.Id);

        // Assert (here using NUnit's constraint-based assertion model.)
        Assert.That(result, Is.Not.Null);  //this is like Assert.NotNull of xUnit
        Assert.That(result!.ProductName, Is.EqualTo("Laptop"));
    }

    //Testcase like Theory and InlineData of xUnit
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public async Task GetAllAsync_WithDifferentPageSizes_ReturnsExpectedNumberOfProducts(
          int pageSize)
    {
        // Arrange
        using var database = new TestDatabaseForNUnit();

        var logger = new Mock<ILogger<ProductService>>();
        var service = new ProductService(database.Context, logger.Object);

        for (int i = 1; i <= 5; i++)
        {
            database.Context.Products.Add(new Product
            {
                ProductName = $"Product {i}",
                Price = i * 100,
                StockLevel = 10
            });
        }

        await database.Context.SaveChangesAsync();

        // Act
        var result = await service.GetAllAsync(
            null, null, false, 1, pageSize);

        // Assert
        Assert.That(result.Items.Count, Is.EqualTo(pageSize));  //Is.EqualTo like .Equal of xUnit
    }


    //Test multiple arguments
    [TestCase(0, 1)]
    [TestCase(-5, 1)]
    [TestCase(150, 100)]
    [TestCase(10, 10)]
    public async Task GetAllAsync_WithInvalidPageSize_ClampsPageSizeCorrectly(
    int requestedPageSize,
    int expectedPageSize)
    {
        // Arrange
        using var database = new TestDatabaseForNUnit();

        var logger = new Mock<ILogger<ProductService>>();
        var service = new ProductService(database.Context, logger.Object);

        for (int i = 1; i <= 5; i++)
        {
            database.Context.Products.Add(new Product
            {
                ProductName = $"Product {i}",
                Price = i * 100,
                StockLevel = 10
            });
        }

        await database.Context.SaveChangesAsync();

        // Act
        var result = await service.GetAllAsync(
            null, null, false, 1, requestedPageSize);

        // Assert
        Assert.That(result.PageSize, Is.EqualTo(expectedPageSize));
        Assert.That(result.Items.Count, Is.EqualTo(Math.Min(expectedPageSize, 5)));
    }
}