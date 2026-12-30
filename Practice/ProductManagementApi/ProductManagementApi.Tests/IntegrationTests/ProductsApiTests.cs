using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProductManagementApi.Data;
using ProductManagementApi.DTOs;
using ProductManagementApi.Models;
using ProductManagementApi.Tests.Factories;
using System.Net;
using System.Net.Http.Json;

namespace ProductManagementApi.Tests.IntegrationTests
{
    public class ProductsApiTests
    {
        //Fake authentication tests verify authorization rules.
        //Flow: 1. Test -> 2. HttpClient -> 3. ASP.NET Core test Host -> 4. Authentication middleware -> 5. Authorization middleware -> 6. ProductsController

        #region GET
        //1. AUTHENTICATION Test

        #region GET ALL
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
            var response = await client.GetAsync("/api/v1/products"); //test service endpoints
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
            var response = await client.GetAsync("/api/v1/products");
            //Here not specified a Test-Role header, the handler creates a Customer.

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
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

        [Fact]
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
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();

            Assert.Contains("\"items\"", content);
            Assert.Contains("\"productName\"", content);
        }

        [Fact]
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
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();

            Assert.Contains("\"data\"", content);
            Assert.Contains("\"pagination\"", content);
            Assert.Contains("\"name\"", content);
            Assert.Contains("\"availableStock\"", content);
        }

        [Fact]
        public async Task GetProducts_V2_WithoutAuthentication_ReturnsUnauthorized()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            var client = factory.CreateClient();

            client.DefaultRequestHeaders.Add("Test-Unauthenticated", "true");

            // Act
            var response = await client.GetAsync("/api/v2/Products");

            // Assert
            Assert.Equal(
                System.Net.HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        #endregion

        #region Get By ID

        //Test6: Test when Product exists by ID
        [Fact]
        public async Task GetProductById_WhenProductExists_ReturnsProduct()
        {
            // Arrange (Create test API)
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // Insert a product into the test database first before sending request
            using (var scope = factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                dbContext.Products.Add(new Product
                {
                    ProductName = "Test Laptop",
                    Price = 1200,
                    StockLevel = 5
                });

                await dbContext.SaveChangesAsync();
            }

            // Act (Send GET /api/v1/products/1 through HttpClient.)
            var response = await client.GetAsync("/api/v1/products/1");
            //API processing: Authentication → Authorization → Controller → ProductService → Database.

            // Assert (erify HTTP 200 and check that the returned DTO contains the expected values.)
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var product = await response.Content
                .ReadFromJsonAsync<ProductResponseDto>();

            Assert.NotNull(product);
            Assert.Equal("Test Laptop", product.ProductName);
            Assert.Equal(1200, product.Price);
            Assert.Equal(5, product.StockLevel);
        }

        //Test7: GET a product that doesn't exist → 404 Not Found.
        [Fact]
        public async Task GetProductById_WhenProductDoesNotExist_ReturnsNotFound()
        {
            // Arrange (No data insert just get product)
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/v1/products/999");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        #endregion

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
                "/api/v1/products",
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
                "/api/v1/products",
                product);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        }


        //Test5: Testing response bodies and database persistence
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
                "/api/v1/products",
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


        //Test8: Duplicate product -> 409 Conflict
        [Fact]
        public async Task CreateProduct_WhenNameAlreadyExists_ReturnsConflict()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            client.DefaultRequestHeaders.Add("Test-Role", "Admin");

            // Insert an existing product
            using (var scope = factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                context.Products.Add(new Product
                {
                    ProductName = "Test Laptop",
                    Price = 1200,
                    StockLevel = 5
                });

                await context.SaveChangesAsync();
            }

            var duplicateProduct = new
            {
                productName = "Test Laptop",
                price = 1500,
                stockLevel = 10
            };

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/v1/products",
                duplicateProduct);

            // Assert
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        //Test9: POST invalid product -> HTTP 400 Bad Request.
        [Fact]
        public async Task CreateProduct_WithInvalidData_ReturnsBadRequest()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            client.DefaultRequestHeaders.Add("Test-Role", "Admin");

            var invalidProduct = new
            {
                productName = "",
                price = -10,
                stockLevel = -5
            };

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/v1/products",
                invalidProduct);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            //Verify validation error details as HTTP 400 alone does not tell whether API returned useful validation details
            var error = await response.Content
                .ReadFromJsonAsync<ValidationProblemDetails>(); //ValidationProblemDetails represents structured validation errors.

            Assert.NotNull(error);
            Assert.NotEmpty(error.Errors); //It verifies that the response contains actual validation errors, rather than simply returning an empty 400 response.
        }

        #endregion

        #region PUT
        //Test10: Test successful product update -> 200 OK
        [Fact]
        public async Task UpdateProduct_WithAdminAuthentication_ReturnsUpdatedProduct()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            client.DefaultRequestHeaders.Add("Test-Role", "Admin");

            int productId;

            // Insert an existing product
            using (var scope = factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var product = new Product
                {
                    ProductName = "Test Laptop",
                    Price = 1200,
                    StockLevel = 5
                };

                context.Products.Add(product);
                await context.SaveChangesAsync();

                productId = product.Id;
            }

            var updatedProduct = new
            {
                productName = "Updated Laptop",
                price = 1500,
                stockLevel = 10
            };

            // Act
            var response = await client.PutAsJsonAsync(
                $"/api/v1/products/{productId}",
                updatedProduct);

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            //Error and Removed these lines because there is no DTO response to deserialize
            //var result = await response.Content
            //    .ReadFromJsonAsync<ProductResponseDto>();

            //Assert.NotNull(result);
            //Assert.Equal(productId, result.Id);
            //Assert.Equal("Updated Laptop", result.ProductName);
            //Assert.Equal(1500, result.Price);
            //Assert.Equal(10, result.StockLevel);

            //verify that the product was actually updated in the database.
            using var verifyScope = factory.Services.CreateScope();

            var verifyContext = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var savedProduct = await verifyContext.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            Assert.NotNull(savedProduct);
            Assert.Equal("Updated Laptop", savedProduct.ProductName);
            Assert.Equal(1500, savedProduct.Price);
            Assert.Equal(10, savedProduct.StockLevel);
        }

        //Test11: Update a product that doesn't exist -> 404 Not Found
        [Fact]
        public async Task UpdateProduct_WhenProductDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            client.DefaultRequestHeaders.Add("Test-Role", "Admin");

            var updatedProduct = new
            {
                productName = "Updated Laptop",
                price = 1500,
                stockLevel = 10
            };

            // Act
            var response = await client.PutAsJsonAsync(
                "/api/v1/products/999",
                updatedProduct);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        //Test12: Customer cannot update a product -> 403 Forbidden
        [Fact]
        public async Task UpdateProduct_WithCustomerAuthentication_ReturnsForbidden()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // Default TestAuthHandler role is Customer.

            //here no need to insert a product into database bcoz Authorization rejects the request before controller attempts to find product

            var updatedProduct = new
            {
                productName = "Updated Laptop",
                price = 1500,
                stockLevel = 10
            };

            // Act
            var response = await client.PutAsJsonAsync(
                "/api/v1/products/1",
                updatedProduct);

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            //but this test will work because TestAuthHandler defaults to Customer when no Test-Role header is supplied.
        }

        #endregion

        #region PATCH

        //Test13: Successfully update partial part of a product
        [Fact]
        public async Task PatchProduct_WithAdminAuthentication_UpdatesOnlySpecifiedFields()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            client.DefaultRequestHeaders.Add("Test-Role", "Admin");

            int productId;

            // Insert existing product
            using (var scope = factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var product = new Product
                {
                    ProductName = "Test Laptop",
                    Price = 1200,
                    StockLevel = 5
                };

                context.Products.Add(product);
                await context.SaveChangesAsync();

                productId = product.Id;
            }

            // Only send the price field
            var patchData = new
            {
                price = 1500
            };

            // Act
            var response = await client.PatchAsJsonAsync(
                $"/api/v1/products/{productId}",
                patchData);

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            // Verify database values
            using var verifyScope = factory.Services.CreateScope();

            var verifyContext = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var savedProduct = await verifyContext.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            Assert.NotNull(savedProduct);

            Assert.Equal("Test Laptop", savedProduct.ProductName);
            Assert.Equal(1500, savedProduct.Price);
            Assert.Equal(5, savedProduct.StockLevel);
        }

        //Test14: Product doesn't exist -> 404 Not Found
        [Fact]
        public async Task PatchProduct_WhenProductDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            client.DefaultRequestHeaders.Add("Test-Role", "Admin");

            var patchData = new
            {
                price = 1500
            };

            // Act
            var response = await client.PatchAsJsonAsync(
                "/api/v1/products/999",
                patchData);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        //Test15: Customer cannot update a product -> 403 Forbidden
        [Fact]
        public async Task PatchProduct_WithCustomerAuthentication_ReturnsForbidden()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // No Test-Role header means the handler defaults to Customer.

            var patchData = new
            {
                price = 1500
            };

            // Act
            var response = await client.PatchAsJsonAsync(
                "/api/v1/products/1",
                patchData);

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        #endregion

        #region DELETE
        //Test16: Admin successfully deletes a product -> 204 No Content
        [Fact]
        public async Task DeleteProduct_WithAdminAuthentication_ReturnsNoContent()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            client.DefaultRequestHeaders.Add("Test-Role", "Admin");

            int productId;

            // Insert an existing product
            using (var scope = factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var product = new Product
                {
                    ProductName = "Test Laptop",
                    Price = 1200,
                    StockLevel = 5
                };

                context.Products.Add(product);
                await context.SaveChangesAsync();

                productId = product.Id;
            }

            // Act
            var response = await client.DeleteAsync(
                $"/api/v1/products/{productId}");

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            // Verify that product was deleted from database
            using var verifyScope = factory.Services.CreateScope();

            var verifyContext = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var deletedProduct = await verifyContext.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            Assert.Null(deletedProduct);
        }

        //Test17: Product doesn't exist -> 404 Not Found
        [Fact]
        public async Task DeleteProduct_WhenProductDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            client.DefaultRequestHeaders.Add("Test-Role", "Admin");

            // Act
            var response = await client.DeleteAsync("/api/v1/products/999");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        //Test18: Customer cannot delete a product -> 403 Forbidden
        [Fact]
        public async Task DeleteProduct_WithCustomerAuthentication_ReturnsForbidden()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // No Test-Role header means Customer.

            // Act
            var response = await client.DeleteAsync("/api/v1/products/1");

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        #endregion

    }
}
