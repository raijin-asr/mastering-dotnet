
using NUnit.Framework;

namespace ProductManagementApi.NUnitTests;


//fixture wide cleanup and dispose of resource
[TestFixture]
public class ProductServiceOneTimeSetupTests
{
    
    // Runs once before all test methods in this fixture.
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        Console.WriteLine("OneTimeSetUp: Runs once before all tests.");
    }

    // Runs before every test method.
    [SetUp]
    public void SetUp()
    {
        Console.WriteLine("SetUp: Runs before a test.");
    }

    [Test]
    public void Test1()
    {
        Console.WriteLine("Executing Test1");
        Assert.That(10, Is.EqualTo(10));
    }

    [Test]
    public void Test2()
    {
        Console.WriteLine("Executing Test2");
        Assert.That("Laptop", Is.EqualTo("Laptop"));
    }

    [Test]
    public void Test3()
    {
        Console.WriteLine("Executing Test3");
        Assert.That(true, Is.True);
    }

    // Runs after every test method.
    [TearDown]
    public void TearDown()
    {
        Console.WriteLine("TearDown: Runs after a test.");
    }

    // Runs once after all test methods in this fixture.
    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        Console.WriteLine("OneTimeTearDown: Runs once after all tests.");
    }
}
