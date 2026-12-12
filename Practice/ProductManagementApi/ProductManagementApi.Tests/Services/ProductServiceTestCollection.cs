using ProductManagementApi.Tests.Services;

[CollectionDefinition("Product Service Collection")] //this name defined here inside bracket is put in test class using it
public class ProductServiceTestCollection
    : ICollectionFixture<ProductServiceFixture>
{
}