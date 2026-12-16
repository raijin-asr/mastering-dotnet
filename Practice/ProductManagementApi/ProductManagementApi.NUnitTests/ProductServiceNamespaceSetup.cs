
namespace ProductManagementApi.NUnitTests;

// Applies to test fixtures in this namespace 
[SetUpFixture]  //this to perform namespace-level initialization and cleanup
public class ProductServiceNamespaceSetup
{
    [OneTimeSetUp]
    public void BeforeNamespaceTests()
    {
        Console.WriteLine(
            "Namespace setup: Before all test fixtures.");
    }

    [OneTimeTearDown]
    public void AfterNamespaceTests()
    {
        Console.WriteLine(
            "Namespace teardown: After all test fixtures.");
    }
}
