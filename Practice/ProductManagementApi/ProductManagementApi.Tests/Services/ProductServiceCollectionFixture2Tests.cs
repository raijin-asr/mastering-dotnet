using ProductManagementApi.Tests.Services;

[Collection("Product Service Collection")]
public class ProductServiceCollectionFixture2Tests
{
    private readonly ProductServiceFixture _fixture;

    public ProductServiceCollectionFixture2Tests(ProductServiceFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void Fixture_IsAvailable()
    {
        Assert.NotNull(_fixture.Database);
    }
}