using ProductManagementApi.Tests.Helpers;

namespace ProductManagementApi.Tests.Services;

//small fixture that shares a TestDatabase among tests in one test class.
public class ProductServiceFixture : IDisposable
{
    public TestDatabase Database { get; }

    //constructor create the database
    public ProductServiceFixture()
    {
        Database = new TestDatabase();
    }

    public void Dispose()
    {
        Database.Dispose(); //released database resource after fixture is no longer needed
    }
}