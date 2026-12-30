
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.VisualBasic;
using ProductManagementApi.Data;
using ProductManagementApi.Models;
using ProductManagementApi.NUnitTests.Factories;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;

namespace ProductManagementApi.NUnitTests;

[TestFixture]
public class ProductsApiNUnitTests
{
    //GET test for Authenticated request
    [Test]
    public async Task GetProducts_WithCustomerAuthentication_ReturnsOk()
    {
        // Arrange (Using WebApplicationFactory for integration testing)
        using var factory = new CustomWebApplicationFactory( //starts an in-memory test server to test Http endpoints without manually staring API
            useTestAuthentication: true);

        var client = factory.CreateClient(); //HttpClient sends requests to in-memory server

        // Act
        var response = await client.GetAsync("/api/v1/Products");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    //GET test for unAuthenticated request
    [Test]
    public async Task GetProducts_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory(
            useTestAuthentication: true);

        var client = factory.CreateClient();

        // Tell our custom fake authentication handler that
        // this request should be treated as unauthenticated.
        client.DefaultRequestHeaders.Add(
            "Test-Unauthenticated", "true");

        // Act
        var response = await client.GetAsync("/api/v1/Products");

        // Assert
        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    //API Versioning Integration Tests

    //insert product into test database for this API versioning integration test
    private static async Task SeedProductAsync(
        CustomWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        dbContext.Products.Add(new Product
        {
            ProductName = "Laptop",
            Price = 1200,
            StockLevel = 10
        });

        await dbContext.SaveChangesAsync();
    }

    [Test]
    public async Task GetProducts_V1_ReturnsOriginalResponse()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory();
        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add("Test-Role", "Customer");

        // Seed product into test database
        await SeedProductAsync(factory);

        // Act
        var response = await client.GetAsync("/api/v1/Products");

        // Assert
        Assert.That(response.IsSuccessStatusCode, Is.True);

        var content = await response.Content.ReadAsStringAsync();

        Assert.That(content, Does.Contain("\"items\""));
        Assert.That(content, Does.Contain("\"productName\""));

    }

    [Test]
    public async Task GetProducts_V2_ReturnsNewResponse()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory();
        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add("Test-Role", "Customer");

        // Seed product into test database
        await SeedProductAsync(factory);

        // Act
        var response = await client.GetAsync("/api/v2/Products");

        // Assert
        Assert.That(response.IsSuccessStatusCode, Is.True);

        var content = await response.Content.ReadAsStringAsync();

        Assert.That(content, Does.Contain("\"data\""));
        Assert.That(content, Does.Contain("\"pagination\""));
        Assert.That(content, Does.Contain("\"name\""));
        Assert.That(content, Does.Contain("\"availableStock\""));
    }

    [Test]
    public async Task GetProducts_V2_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory();
        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add("Test-Unauthenticated", "true");

        // Seed product into test database
        await SeedProductAsync(factory);

        // Act
        var response = await client.GetAsync("/api/v2/Products");

        // Assert
        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Unauthorized));
    }


    //POST test for Admit can create a product
    [Test]
    public async Task CreateProduct_WithAdminAuthentication_ReturnsCreated()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory(
            useTestAuthentication: true);

        var client = factory.CreateClient();

        // Simulate an Admin user so that no need to register real user or generate JWT
        client.DefaultRequestHeaders.Add("Test-Role", "Admin");

        var newProduct = new
        {
            ProductName = "Laptop",
            Price = 1200m,
            StockLevel = 10
        };

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/v1/Products",
            newProduct);

        // Assert
        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Created));
    }


    //POST test 403 forbidden as customer cannot create a product
    [Test]
    public async Task CreateProduct_WithCustomerAuthentication_ReturnsForbidden()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory(
            useTestAuthentication: true);

        var client = factory.CreateClient();

        // Simulate an authenticated Customer
        client.DefaultRequestHeaders.Add("Test-Role", "Customer");

        var newProduct = new
        {
            ProductName = "Keyboard",
            Price = 50m,
            StockLevel = 20
        };

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/v1/Products",
            newProduct);

        // Assert
        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Forbidden));
    }

    //PUT test where Admin updates product

    [Test]
    public async Task UpdateProduct_WithAdminAuthentication_ReturnsNoContent()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory(
            useTestAuthentication: true);

        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add("Test-Role", "Admin");

        // 1. Insert an existing product into the test database.
        int productId;

        //here create scope to obtain instance of context by registering it using DI
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var product = new Product
            {
                ProductName = "Old Laptop",
                Price = 1000m,
                StockLevel = 5
            };

            context.Products.Add(product);
            await context.SaveChangesAsync();

            productId = product.Id;
        }

        // 2. Prepare updated product data.
        var updatedProduct = new
        {
            ProductName = "Updated Laptop",
            Price = 1500m,
            StockLevel = 10
        };

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/v1/Products/{productId}",
            updatedProduct);

        // Assert
        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.NoContent));

        // 3. Verify that the database was actually updated.
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var product = await context.Products.FindAsync(productId);

            Assert.That(product, Is.Not.Null);
            Assert.That(product!.ProductName, Is.EqualTo("Updated Laptop"));
            Assert.That(product.Price, Is.EqualTo(1500m));
            Assert.That(product.StockLevel, Is.EqualTo(10));
        }
    }

    //DELETE test Admin delete product

    [Test]
    public async Task DeleteProduct_WithAdminAuthentication_ReturnsNoContent()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory(
            useTestAuthentication: true);

        var client = factory.CreateClient();

        // Simulate Admin authentication
        client.DefaultRequestHeaders.Add("Test-Role", "Admin");

        // 1. Insert a product into the test database.
        int productId;

        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var product = new Product
            {
                ProductName = "Mouse",
                Price = 25m,
                StockLevel = 15
            };

            context.Products.Add(product);
            await context.SaveChangesAsync();

            productId = product.Id;
        }

        // Act
        var response = await client.DeleteAsync(
            $"/api/v1/Products/{productId}");

        // Assert
        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.NoContent));

        // 2. Verify that the product was deleted.
        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var deletedProduct = await context.Products
                .FindAsync(productId);

            Assert.That(deletedProduct, Is.Null);
        }
    }


    //POST Test if invalid input data are rejected

    [Test]
    public async Task CreateProduct_WithInvalidData_ReturnsBadRequest()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory(
            useTestAuthentication: true);

        var client = factory.CreateClient();

        //Not testing validation attribute in isolation but Testing whether the complete HTTP pipeline correctly handles invalid input.

        // Simulate Admin authentication so that request can reach validation stage
        client.DefaultRequestHeaders.Add("Test-Role", "Admin");

        // Invalid product: required ProductName is missing
        var invalidProduct = new
        {
            ProductName = "",
            Price = 100m,
            StockLevel = 10
        };

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/v1/Products",
            invalidProduct);

        // Assert
        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.BadRequest)); //400 Bad Request
    }


    //Test actual JWT token auth pipeline instead of fake auth

    [Test]
    public async Task GetProducts_WithValidJwt_ReturnsOk()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory(
            useTestAuthentication: false); //here false means NOT fake test auth but real auth

        var client = factory.CreateClient();

        // Generate a real JWT
        var token = GenerateJwtToken();

        // Send JWT using the standard Bearer authentication header
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", token);

        // Act (send JWTs to protected API endpoints)
        var response = await client.GetAsync("/api/v1/Products");

        // Assert
        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.OK)); //200 OK for successful auth
    }

    //helper method to generate real JWT token
    private static string GenerateJwtToken()
    {
        // Must match the same JWT settings configured in the factory
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                "integration-test-signing-key-12345678901234567890"));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
        new Claim(ClaimTypes.NameIdentifier, "test-user-001"),
        new Claim(ClaimTypes.Name, "TestCustomer"),
        new Claim(ClaimTypes.Role, "Customer")
    };

        var token = new JwtSecurityToken(
            issuer: "ProductManagementApi.Tests",
            audience: "ProductManagementApi.Tests",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

}
