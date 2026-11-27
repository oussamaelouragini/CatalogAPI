using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProductCatalog.Api.Data;
using ProductCatalog.Api.Models;
using Xunit;

namespace ProductCatalog.Tests;

public class ProductIntegrationTests :
    IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ProductIntegrationTests(
        WebApplicationFactory<Program> factory)
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "ConnectionStrings__CatalogDbConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var password =
                Environment.GetEnvironmentVariable("DB_SA_PASSWORD")
                ?? throw new InvalidOperationException(
                    "DB_SA_PASSWORD environment variable is required.");

            connectionString =
                $"Server=localhost,1433;Database=CatalogDb;User Id=sa;Password={password};TrustServerCertificate=True;";
        }

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<AppDbContext>();
                services.RemoveAll<DbContextOptions<AppDbContext>>();

                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseSqlServer(connectionString);
                });
            });
        });
    }

    [Fact]
    public async Task AddProduct_And_VerifyPersistenceInRealDatabase()
    {
        var client = _factory.CreateClient();

        var uniqueName =
            "Serveur-Rack-" + Guid.NewGuid().ToString().Substring(0, 6);

        var product = new Product
        {
            Name = uniqueName,
            Price = 1299.99m
        };

        // 1. Insertion via API
        var postResponse = await client.PostAsJsonAsync(
            "/api/products", product);

        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        // 2. Vérification directe dans SQL Server
        using var scope = _factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var persistedProduct = await db.Products
            .FirstOrDefaultAsync(p => p.Name == uniqueName);

        Assert.NotNull(persistedProduct);
        Assert.Equal(1299.99m, persistedProduct.Price);
    }
}
