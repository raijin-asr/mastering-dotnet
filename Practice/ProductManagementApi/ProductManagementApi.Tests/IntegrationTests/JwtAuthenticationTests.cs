using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ProductManagementApi.DTOs.Auth;
using ProductManagementApi.Models;
using ProductManagementApi.Tests.Factories;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;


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
                "/api/Auth/Register", registerDto);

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
                "/api/Auth/Login", loginDto);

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
                "/api/Auth/Register", registerDto);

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
                "/api/Auth/Login", loginDto);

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
                "/api/Auth/LoggedInUser");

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
                "/api/Auth/Register", registerDto);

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
                "/api/Auth/Login", loginDto);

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
                "/api/Auth/Login", loginDto);  //this route is how Login of Authcontroller accessed 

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
                "/api/Auth/Register", registerDto);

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
                "/api/Auth/Login", loginDto);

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
                "/api/Products", product);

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
                "/api/Auth/Register", registerDto);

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
                "/api/Auth/Login", loginDto);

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
                "/api/Products", product);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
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
