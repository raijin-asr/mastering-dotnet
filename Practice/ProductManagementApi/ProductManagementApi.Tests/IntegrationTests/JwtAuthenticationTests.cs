using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using ProductManagementApi.Data;
using ProductManagementApi.DTOs;
using ProductManagementApi.DTOs.Auth;
using ProductManagementApi.Models;
using ProductManagementApi.Tests.Factories;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;


namespace ProductManagementApi.Tests.IntegrationTests
{
    public class JwtAuthenticationTests
    {
        #region Authentication
        //Real JWT tests verify token generation, token validation, claims extraction, and authentication.
        //Test1: Valid Login to generate JWT token
        [Fact]
        public async Task Login_WithValidCredentials_ReturnsJwtToken()
        {
            // 1.Arrange
            //a.Creates a test API host.
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false); //this false says use JWT auth

            var client = factory.CreateClient();

            //b.Registers a user through the actual registration endpoint.
            var registerDto = new RegisterDto
            {
                Email = "jwtuser@test.com",
                Password = "Test@12345"
            };

            var registerResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Register", registerDto);

            Assert.Equal(
                HttpStatusCode.Created,
                registerResponse.StatusCode);

            //c.Logs in using the actual login endpoint
            var loginDto = new LoginDto
            {
                Email = "jwtuser@test.com",
                Password = "Test@12345"
            };

            // 2.Act
            var response = await client.PostAsJsonAsync(
                "/api/v1/Auth/Login", loginDto);

            // 3.Assert
            //d.Checks for HTTP 200.
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            //e.Checks that a non-empty JWT token is returned.
            var result = await response.Content.ReadFromJsonAsync<
                System.Text.Json.JsonElement>();

            Assert.True(result.TryGetProperty("token", out var token));
            Assert.False(string.IsNullOrWhiteSpace(token.GetString()));

            //above test only proves that your API generates and returns a token.
            //It does not yet prove that the API can validate that token and use its claims to authorize requests.
        }

        //Test2: Use the generated JWT to access a protected endpoint
        public async Task UseGeneratedJWT_AccessProtectedEndpoints()
        {
            // 1.Arrange
            //a.Creates a test API host.
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false); //this false says use JWT auth

            var client = factory.CreateClient();

            //b.Registers a user through the actual registration endpoint.
            var registerDto = new RegisterDto
            {
                Email = "jwtuser@test.com",
                Password = "Test@12345"
            };

            var registerResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Register", registerDto);

            // Ensure registration succeeded.
            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            //c.Logs in using the actual login endpoint
            var loginDto = new LoginDto
            {
                Email = "jwtuser@test.com",
                Password = "Test@12345"
            };

            // 2.Act
            var loginResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Login", loginDto);

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            // Deserialize login JSON response.
            var loginResult = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginResult);
            Assert.False(string.IsNullOrWhiteSpace(loginResult.Token));

            // Attach JWT to the Authorization header.
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginResult.Token);

            // Access protected endpoint.
            var response = await client.GetAsync(
                "/api/v1/Auth/LoggedInUser");

            // 3.Assert
            //d.Checks for HTTP 200.
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var userResult = await response.Content
                .ReadFromJsonAsync<System.Text.Json.JsonElement>();

            Assert.Equal(
                "jwtuser@test.com",
                userResult.GetProperty("email").GetString());

            Assert.False(string.IsNullOrWhiteSpace(
                userResult.GetProperty("userId").GetString()));


        }

        //Test3: Login with incorrect password
        [Fact]
        public async Task Login_WithIncorrectPassword_ReturnsUnauthorized()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false);

            var client = factory.CreateClient();

            // Register a valid user first.
            var registerDto = new RegisterDto
            {
                Email = "jwtuser@test.com",
                Password = "Test@12345"
            };

            var registerResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Register", registerDto);

            Assert.Equal(
                HttpStatusCode.Created,
                registerResponse.StatusCode);

            // Prepare login with incorrect password.
            var loginDto = new LoginDto
            {
                Email = "jwtuser@test.com",
                Password = "WrongPassword@123" //here put wrong password
            };

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/v1/Auth/Login", loginDto);

            // Assert
            Assert.Equal(
                HttpStatusCode.Unauthorized, //direcly check incorrect login
                response.StatusCode);
        }

        //Test4: Login with an unregisterd email
        [Fact]
        public async Task Login_WithUnregisteredEmail_ReturnsUnauthorized()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false);

            var client = factory.CreateClient();

            // Directly try login with unregisterd email without registration
            var loginDto = new LoginDto
            {
                Email = "wrongemail@test.com", //here put wrong email
                Password = "WrongPassword@123"
            };

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/v1/Auth/Login", loginDto);  //this route is how Login of Authcontroller accessed 

            // Assert
            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        #endregion

        #region Authorization
        //-----Test Verify Authorization Customer vs Admin using real JWTs
        
        
        //Test5: Customer cannot create a product
        [Fact]
        public async Task CreateProduct_WithCustomerJwt_ReturnsForbidden()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false);

            var client = factory.CreateClient();

            // Register a valid user first.
            var registerDto = new RegisterDto
            {
                Email = "jwtuser@test.com",
                Password = "Test@12345"
            };

            var registerResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Register", registerDto);

            Assert.Equal(
                HttpStatusCode.Created,
                registerResponse.StatusCode);

            var loginDto = new LoginDto
            {
                Email = "jwtuser@test.com",
                Password = "Test@12345"
            };

            // Act
            var loginResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Login", loginDto);

            // Assert
            //Checks for HTTP 200.
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);


            // Deserialize login JSON response.
            var loginResult = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginResult);
            Assert.False(string.IsNullOrWhiteSpace(loginResult.Token));

            // Set the Authorization header to Bearer
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginResult.Token);

            //Initialize product to create it
            var product = new
            {
                productName = "JWT Test Laptop",
                price = 1200,
                stockLevel = 5
            };

            //Act
            // Customer attempts to create a product using POST of admin level
            var response = await client.PostAsJsonAsync(
                "/api/v1/Products", product);

            // 3.Assert
            //d.Checks for HttpStatusCode Forbidden.
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        }

        //Test6:Admin JWT can create a product
        [Fact]
        public async Task CreateProduct_WithAdminJwt_ReturnsCreated()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false); //false means real JWT Auth used

            var client = factory.CreateClient();

            // Register a valid user first.
            var registerDto = new RegisterDto
            {
                Email = "jwtuser@test.com",
                Password = "Test@12345"
            };

            var registerResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Register", registerDto);

            Assert.Equal(HttpStatusCode.Created,registerResponse.StatusCode);

            //Retrieve User from test database's Identity UserManager type ApplicationUser
            using var scope = factory.Services.CreateScope();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = await userManager.FindByEmailAsync("jwtuser@test.com");

            Assert.NotNull(user);

            //Add the Admin role using AddToRoleAsync
            var roleResult = await userManager.AddToRoleAsync(user, "Admin");
            Assert.True(roleResult.Succeeded);

            //Since test environment already creates the Admin and Customer roles during application startup, so no need to create them again.

            //Log in using that user's credentials.
            var loginDto = new LoginDto
            {
                Email = "jwtuser@test.com",
                Password = "Test@12345"
            };

            // Act
            var loginResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Login", loginDto);

            // Assert
            //Checks for HTTP 200.
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);


            // Deserialize login JSON response.
            var loginResult = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginResult);
            Assert.False(string.IsNullOrWhiteSpace(loginResult.Token));

            // Set the Authorization header to Bearer
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginResult.Token);

            //Initialize product to create it
            var product = new
            {
                productName = "JWT Test Laptop",
                price = 1200,
                stockLevel = 5
            };

            // ADMIN attempts to create a product.
            var response = await client.PostAsJsonAsync(
                "/api/v1/Products", product);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }


        //Test7: Admin JWT can update a product
        [Fact]
        public async Task UpdateProduct_WithAdminJwt_ReturnsNoContent()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false); //false means real JWT Auth used

            var client = factory.CreateClient();

            // Register a valid user first.
            var registerDto = new RegisterDto
            {
                Email = "jwtUpdate@test.com",
                Password = "Test@12345"
            };

            var registerResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Register", registerDto);

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            //Retrieve User from test database's Identity UserManager type ApplicationUser
            using var scope = factory.Services.CreateScope();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = await userManager.FindByEmailAsync("jwtUpdate@test.com");

            Assert.NotNull(user);

            //Add the Admin role using AddToRoleAsync
            var roleResult = await userManager.AddToRoleAsync(user, "Admin");
            Assert.True(roleResult.Succeeded);

            //Since test environment already creates the Admin and Customer roles during application startup, so no need to create them again.

            //Log in using that user's credentials.
            var loginDto = new LoginDto
            {
                Email = "jwtUpdate@test.com",
                Password = "Test@12345"
            };

            // Act
            var loginResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Login", loginDto);

            // Assert
            //Checks for HTTP 200.
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);


            // Deserialize login JSON response.
            var loginResult = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginResult);
            Assert.False(string.IsNullOrWhiteSpace(loginResult.Token));

            // Set the Authorization header to Bearer
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginResult.Token);

            //Prepare the product data for the POST request.
            var product = new
            {
                productName = "JWT Test Laptop",
                price = 1200,
                stockLevel = 5
            };

            // ADMIN attempts to create a product.
            var createdResponse= await client.PostAsJsonAsync(
                "/api/v1/Products", product);

            // Assert
            Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);

            var createdResult = await createdResponse.Content
                .ReadFromJsonAsync<ProductResponseDto>();

            Assert.NotNull(createdResult);

            var updateDto = new UpdateProductDto
            {
                ProductName = "Updated Laptop",
                Price = 1500,
                StockLevel = 10
            };

            // ADMIN attempts to UPDATE an existing product.
            var response = await client.PutAsJsonAsync(
                $"/api/v1/Products/{createdResult.Id}",
                updateDto);

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            using var verifyScope = factory.Services.CreateScope();

            var verifyContext = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var updatedProduct = await verifyContext.Products
                .FirstOrDefaultAsync(p => p.Id == createdResult.Id);

            Assert.NotNull(updatedProduct);
            Assert.Equal("Updated Laptop", updatedProduct.ProductName);
            Assert.Equal(1500, updatedProduct.Price);
            Assert.Equal(10, updatedProduct.StockLevel);
        }

        //Test8: Customer JWT cannot update a product
        [Fact]
        public async Task UpdateProduct_WithCustomerJwt_ReturnsForbidden()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false); //false means real JWT Auth used

            var client = factory.CreateClient();

            // Register a valid user first.
            var registerDto = new RegisterDto
            {
                Email = "customerJwtUpdate@test.com",
                Password = "Test@12345"
            };

            var registerResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Register", registerDto);

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            // Create a product directly in the test database using AppDbContext.
            // We do this because Customers are not authorized to create products through POST.
            int productId;

            using (var scope = factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var product = new Product
                {
                    ProductName = "JWT Test Laptop",
                    Price = 1200,
                    StockLevel = 5
                };

                context.Products.Add(product);

                await context.SaveChangesAsync();

                productId = product.Id;
            }

            //Log in using that user's credentials.
            var loginDto = new LoginDto
            {
                Email = "customerJwtUpdate@test.com",
                Password = "Test@12345"
            };

            // Act
            var loginResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Login", loginDto);

            // Assert
            //Checks for HTTP 200.
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);


            // Deserialize login JSON response.
            var loginResult = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginResult);
            Assert.False(string.IsNullOrWhiteSpace(loginResult.Token));

            // Set the Authorization header to Bearer
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginResult.Token);

            var updateDto = new UpdateProductDto
            {
                ProductName = "Updated Laptop by Customer",
                Price = 1500,
                StockLevel = 10
            };

            // Customer attempts to UPDATE an existing product.
            var response = await client.PutAsJsonAsync(
                $"/api/v1/Products/{productId}",
                updateDto);

            // Assert (API returns 403 Forbidden as Customer cannot update product)
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            // Verify that the product was not modified.
            using var verifyScope = factory.Services.CreateScope();

            var verifyContext = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var savedProduct = await verifyContext.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            Assert.NotNull(savedProduct);
            Assert.Equal("JWT Test Laptop", savedProduct.ProductName);
            Assert.Equal(1200, savedProduct.Price);
            Assert.Equal(5, savedProduct.StockLevel);
        }


        // Test9: Admin JWT can delete a product
        [Fact]
        public async Task DeleteProduct_WithAdminJwt_ReturnsNoContent()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false); // Use real JWT authentication

            var client = factory.CreateClient();

            // 1. Register a user.
            var registerDto = new RegisterDto
            {
                Email = "jwtdelete@test.com",
                Password = "Test@12345"
            };

            var registerResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Register", registerDto);

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            // 2. Retrieve the registered user using UserManager.
            using var scope = factory.Services.CreateScope();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = await userManager.FindByEmailAsync("jwtdelete@test.com");

            Assert.NotNull(user);

            // 3. Assign Admin role.
            var roleResult = await userManager.AddToRoleAsync(user, "Admin");

            Assert.True(roleResult.Succeeded);

            // 4. Login using the user's credentials.
            var loginDto = new LoginDto
            {
                Email = "jwtdelete@test.com",
                Password = "Test@12345"
            };

            var loginResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Login", loginDto);

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            // 5. Deserialize login response and retrieve JWT.
            var loginResult = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginResult);
            Assert.False(string.IsNullOrWhiteSpace(loginResult.Token));

            // 6. Attach Admin JWT to Authorization header.
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginResult.Token);

            // 7. Create a product directly in the test database.
            int productId;

            using (var productScope = factory.Services.CreateScope())
            {
                var context = productScope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var product = new Product
                {
                    ProductName = "JWT Delete Laptop",
                    Price = 1200,
                    StockLevel = 5
                };

                context.Products.Add(product);

                await context.SaveChangesAsync();

                productId = product.Id;
            }

            // 8. Admin attempts to DELETE the existing product.
            var response = await client.DeleteAsync(
                $"/api/v1/Products/{productId}");

            // Assert successful deletion.
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            // 9. Verify that the product was deleted from the database.
            using var verifyScope = factory.Services.CreateScope();

            var verifyContext = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var deletedProduct = await verifyContext.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            Assert.Null(deletedProduct); //here check null as its deleted
        }

        //Test10: Customer JWT cannot delete a product
        [Fact]
        public async Task DeleteProduct_WithCustomerJwt_ReturnsForbidden()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false); // Use real JWT authentication

            var client = factory.CreateClient();

            // 1. Register a Customer.
            // Registration automatically assigns the Customer role.
            var registerDto = new RegisterDto
            {
                Email = "jwtcustomerdelete@test.com",
                Password = "Test@12345"
            };

            var registerResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Register", registerDto);

            Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

            // 2. Create a product directly in the test database.
            int productId;

            //i use create scope manually as there is no HTTP request when directly accessing database as ASP.NET core create scope normally on HTTP Request
            using (var scope = factory.Services.CreateScope()) 
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var product = new Product
                {
                    ProductName = "JWT Customer Delete Laptop",
                    Price = 1200,
                    StockLevel = 5
                };

                context.Products.Add(product);

                await context.SaveChangesAsync();

                productId = product.Id;
            }

            // 3. Login using Customer credentials.
            var loginDto = new LoginDto
            {
                Email = "jwtcustomerdelete@test.com",
                Password = "Test@12345"
            };

            var loginResponse = await client.PostAsJsonAsync(
                "/api/v1/Auth/Login", loginDto);

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            // 4. Deserialize login response and retrieve JWT.
            var loginResult = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginResult);
            Assert.False(string.IsNullOrWhiteSpace(loginResult.Token));

            // 5. Attach Customer JWT to Authorization header.
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginResult.Token);

            // 6. Customer attempts to DELETE the existing product.
            var response = await client.DeleteAsync(
                $"/api/v1/Products/{productId}");

            // Assert that the Customer is forbidden.
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            // 7. Verify that the product still exists in the database.
            using var verifyScope = factory.Services.CreateScope();
            //here using word ensures the scope is disposed automatically when the surrounding block or method finishes.

            var verifyContext = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var savedProduct = await verifyContext.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            Assert.NotNull(savedProduct); //here check notnull coz its not deleted

            // Verify that its original values remain unchanged.
            Assert.Equal("JWT Customer Delete Laptop", savedProduct.ProductName);
            Assert.Equal(1200, savedProduct.Price);
            Assert.Equal(5, savedProduct.StockLevel);
        }

        //Test11: Anonymous user cannot delete a product
        [Fact]
        public async Task DeleteProduct_WithoutJwt_ReturnsUnauthorized()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false); // Use real JWT authentication

            var client = factory.CreateClient();

   
            // 1. Create a product directly in the test database.
            int productId;

            //i use create scope manually as there is no HTTP request when directly accessing database as ASP.NET core create scope normally on HTTP Request
            using (var scope = factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                //create a product
                var product = new Product
                {
                    ProductName = "JWT Anonymous Delete Laptop",
                    Price = 1200,
                    StockLevel = 5
                };

                //add it to context
                context.Products.Add(product);

                await context.SaveChangesAsync();

                //capture generated product id
                productId = product.Id;
            }

  
            // 2. Anonymous attempts to DELETE the existing product.
            var response = await client.DeleteAsync(
                $"/api/v1/Products/{productId}");

            // Assert that the Anonymous is UNAUTHORIZED.
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

            // 7. Verify that the product still exists in the database.
            using var verifyScope = factory.Services.CreateScope();
            //here using word ensures the scope is disposed automatically when the surrounding block or method finishes.

            var verifyContext = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var savedProduct = await verifyContext.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            Assert.NotNull(savedProduct); //here check notnull coz its not deleted

            // Verify that its original values remain unchanged.
            Assert.Equal("JWT Anonymous Delete Laptop", savedProduct.ProductName);
            Assert.Equal(1200, savedProduct.Price);
            Assert.Equal(5, savedProduct.StockLevel);
        }


        //Test12: Invalid JWT cannot delete a product
        [Fact]
        public async Task DeleteProduct_WithInvalidJwt_ReturnsUnauthorized()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false); // Use real JWT authentication

            var client = factory.CreateClient();

            // 1. Create a product directly in the test database.
            int productId;

            //i use create scope manually as there is no HTTP request when directly accessing database as ASP.NET core create scope normally on HTTP Request
            using (var scope = factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var product = new Product
                {
                    ProductName = "Invalid JWT Delete Laptop",
                    Price = 1200,
                    StockLevel = 5
                };

                context.Products.Add(product);

                await context.SaveChangesAsync();

                productId = product.Id;
            }

            // 2. Attach INVALID JWT to Authorization header.
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", "invalid.jwt.Token");

            // 3. Request with an invalid JWT attempts to DELETE the product.
            var response = await client.DeleteAsync(
                $"/api/v1/Products/{productId}");

            // Assert that the request is rejected because the JWT is invalid.
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

            // 4. Verify that the product still exists in the database.
            using var verifyScope = factory.Services.CreateScope();
            //here using word ensures the scope is disposed automatically when the surrounding block or method finishes.

            var verifyContext = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var savedProduct = await verifyContext.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            Assert.NotNull(savedProduct); //here check notnull coz its not deleted

            // Verify that its original values remain unchanged.
            Assert.Equal("Invalid JWT Delete Laptop", savedProduct.ProductName);
            Assert.Equal(1200, savedProduct.Price);
            Assert.Equal(5, savedProduct.StockLevel);
        }

        //Test13: Expired JWT cannot delete a product
        [Fact]
        public async Task DeleteProduct_WithExpiredJwt_ReturnsUnauthorized()
        {
            // Arrange
            //1. Create a factory
            using var factory = new CustomWebApplicationFactory(
                useTestAuthentication: false); // Use real JWT authentication

            var client = factory.CreateClient();

            // 2. Create a product directly in the test database.
            int productId;

            //i use create scope manually as there is no HTTP request when directly accessing database as ASP.NET core create scope normally on HTTP Request
            using (var scope = factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var product = new Product
                {
                    ProductName = "Expired JWT Delete Laptop",
                    Price = 1200,
                    StockLevel = 5
                };

                context.Products.Add(product);

                await context.SaveChangesAsync();

                productId = product.Id;
            }

            // Generate an expired JWT manually.

            // 1. Use the same signing key configured in CustomWebApplicationFactory.
            var securityKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    "integration-test-signing-key-12345678901234567890"));

            // 2. Create signing credentials.
            var credentials = new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256);

            // 3. Create an expired JWT.
            var expiredToken = new JwtSecurityToken(
                issuer: "ProductManagementApi.Tests",
                audience: "ProductManagementApi.Tests",
                claims: new[]
                {
                    new Claim(ClaimTypes.Name, "expireduser@test.com"),
                    new Claim(ClaimTypes.NameIdentifier, "expired-user-id")
                },
                expires: DateTime.UtcNow.AddMinutes(-5),
                signingCredentials: credentials);

            // 4. Convert JWT object into a string.
            var token = new JwtSecurityTokenHandler()
                .WriteToken(expiredToken);

            // 5. Attach expired JWT to Authorization header.
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            // 6. Request with an expired JWT attempts to DELETE the product.
            var response = await client.DeleteAsync(
                $"/api/v1/Products/{productId}");

            // Assert that the request is rejected because the JWT is expired.
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

            // 7. Verify that the product still exists in the database.
            using var verifyScope = factory.Services.CreateScope();
            //here using word ensures the scope is disposed automatically when the surrounding block or method finishes.

            var verifyContext = verifyScope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var savedProduct = await verifyContext.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            Assert.NotNull(savedProduct); //here check notnull coz its not deleted

            // Verify that its original values remain unchanged.
            Assert.Equal("Expired JWT Delete Laptop", savedProduct.ProductName);
            Assert.Equal(1200, savedProduct.Price);
            Assert.Equal(5, savedProduct.StockLevel);
        }


        #endregion
    }
}

//Model
public class LoginResponse
{
    //JSON properties are automatically mapped to these C# properties by ReadFromJsonAsync
    public string Token { get; set; } = string.Empty;
    public DateTime Expiration { get; set; }
    public string Email { get; set; } = string.Empty;
}
