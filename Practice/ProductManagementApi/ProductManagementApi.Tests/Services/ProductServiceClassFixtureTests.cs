using Microsoft.Extensions.Logging;
using Moq;
using ProductManagementApi.Models;
using ProductManagementApi.Services;

namespace ProductManagementApi.Tests.Services;

public class ProductServiceClassFixtureTests
    : IClassFixture<ProductServiceFixture>
{
    //this test class uses fixture to be shared in this one test class
    private readonly ProductServiceFixture _fixture;

    public ProductServiceClassFixtureTests(ProductServiceFixture fixture)
    {
        _fixture = fixture; //with this fixture created by xUnit, both Test1 and 2 receives same fixture
    }

    //Test1: Get existing product
    [Fact]
    public async Task GetByIdAsync_ReturnsProduct_WhenProductExists()
    {
        // Arrange
        var context = _fixture.Database.Context; //shared fixture accessed

        context.Products.Add(new Product
        {
            ProductName = "Laptop",
            Price = 1000,
            StockLevel = 10
        });

        await context.SaveChangesAsync();

        var logger = new Mock<ILogger<ProductService>>();
        var service = new ProductService(context, logger.Object);

        // Act
        var result = await service.GetByIdAsync(1);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Laptop", result.ProductName);
    }


    //Test2: Get null in non existing product
    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenProductDoesNotExist()
    {
        // Arrange
        var logger = new Mock<ILogger<ProductService>>();
        var service = new ProductService(
            _fixture.Database.Context, logger.Object); //it also get same fixture

        // Act
        var result = await service.GetByIdAsync(999);

        // Assert
        Assert.Null(result);
    }
}