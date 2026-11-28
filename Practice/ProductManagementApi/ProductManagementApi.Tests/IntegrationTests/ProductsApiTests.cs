using ProductManagementApi.Tests.Factories;
using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ProductManagementApi.Data;
using ProductManagementApi.DTOs;
using Microsoft.EntityFrameworkCore;

namespace ProductManagementApi.Tests.IntegrationTests
{
    public class ProductsApiTests
    {

        //Flow: 1. Test -> 2. HttpClient -> 3. ASP.NET Core test Host -> 4. Authentication middleware -> 5. Authorization middleware -> 6. ProductsController

        #region GET
        //1. AUTHENTICATION Test
        //Test1: unauthenticated test for later use
        [Fact]
        public async Task GetProducts_WithoutAuthentication_ReturnsUnauthorized()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(); //create an instance of custom factory
            //factory starts API in a test host

            using var client = factory.CreateClient(); //use factory to create HttpClient
                                                       //CreateClient() gives an HTTP client connected to that test host.

            // Tell TestAuthHandler NOT to authenticate this request.
            client.DefaultRequestHeaders.Add(
                "Test-Unauthenticated", "true");

            // Act
            var response = await client.GetAsync("/api/products"); //test service endpoints
            //sends an HTTP GET request to products endpoints

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        //Test2: Testing Authenticated GET endpoints accessible by Customer
        [Fact]
        public async Task GetProducts_WithCustomerAuthentication_ReturnsOk()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/products");
            //Here not specified a Test-Role header, the handler creates a Customer.

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }


        #endregion

        #region POST

        //2. AUTHORIZATION Test
        //Test3: Test Customer cannot access Admin-only endpoint
        [Fact]
        public async Task CreateProduct_WithCustomerAuthentication_ReturnsForbidden()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var product = new
            {
                productName = "Test Mobile",
                price = 500,
                stockLevel = 10
            };

            // Act
            var response = await client.PostAsJsonAsync( 
                "/api/products",
                product);

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }


        //Test4: Test Admin can access the endpoint specifying Test-Role
        [Fact]
        public async Task CreateProduct_WithAdminAuthentication_ReturnsCreated()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            //Tells fake handler to authenticate this request as an Admin.
            client.DefaultRequestHeaders.Add("Test-Role", "Admin");

            var product = new
            {
                productName = "Test Mobile",
                price = 500,
                stockLevel = 10
            };

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/products",
                product);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        }


        //Testing response bodies and database persistence
        //Since HTTP 201 alone doesn't prove that the API returned the correct product information or saved it correctly.
        [Fact]
        public async Task CreateProduct_WithAdminAuthentication_ReturnsCreatedProduct()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            client.DefaultRequestHeaders.Add("Test-Role", "Admin");

            var product = new
            {
                productName = "Test Mobile",
                price = 500,
                stockLevel = 10
            };

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/products",
                product);

            // Assert - Check HTTP status
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            //1. Testing Reponse Data
            // Read JSON response & convert into DTO (Deserialization)
            var createdProduct = await response.Content
                .ReadFromJsonAsync<ProductResponseDto>();

            // Check returned product data of API
            Assert.NotNull(createdProduct);
            Assert.True(createdProduct.Id > 0); //verify that EF Core to generate a valid database ID.
            Assert.Equal("Test Mobile", createdProduct.ProductName);
            Assert.Equal(500, createdProduct.Price);
            Assert.Equal(10, createdProduct.StockLevel);

            //2. Database Persistence
            //Checking whether product was acutally saved to database
            using var scope = factory.Services.CreateScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<AppDbContext>(); //retrieve the same AppDbContext registration to inspect the database.

            var savedProduct = await dbContext.Products
                .FirstOrDefaultAsync(p => p.ProductName == "Test Mobile");

            Assert.NotNull(savedProduct);
            Assert.Equal(500, savedProduct.Price);
            Assert.Equal(10, savedProduct.StockLevel);
        }

        #endregion

    }
}
