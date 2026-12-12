using ProductManagementApi.Tests.Services;

[Collection("Product Service Collection")] //same name as CollectionDefinition defined
public class ProductServiceCollectionFixture1Tests
{
    private readonly ProductServiceFixture _fixture;

    public ProductServiceCollectionFixture1Tests(ProductServiceFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void Fixture_IsAvailable()
    {
        Assert.NotNull(_fixture.Database);
    }
}