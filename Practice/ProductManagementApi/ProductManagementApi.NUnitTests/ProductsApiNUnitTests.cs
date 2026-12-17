
using Microsoft.Extensions.DependencyInjection;
using ProductManagementApi.Data;
using ProductManagementApi.Models;
using ProductManagementApi.NUnitTests.Factories;
using System.Net;
using System.Net.Http.Json;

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
        var response = await client.GetAsync("/api/Products");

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
        var response = await client.GetAsync("/api/Products");

        // Assert
        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Unauthorized));
    }

  
}
