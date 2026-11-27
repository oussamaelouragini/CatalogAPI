
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProductCatalog.Api.Data;
using ProductCatalog.Api.Models;

namespace ProductCatalog.Tests;

public class ProductUnitTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ProductUnitTests(WebApplicationFactory<Program> factory)
    {
        // Un nom unique par instance de test, partagé entre ses contextes EF Core
        var databaseName = "UnitTestingDb_" + Guid.NewGuid();

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                // Supprimer la configuration SQL Server existante
                services.RemoveAll<AppDbContext>();
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

                // Utiliser une base de données en mémoire pour les tests
                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseInMemoryDatabase(databaseName);
                });
            });
        });
    }

    [Fact]
    public async Task AddProduct_ReturnsCreated_WhenProductIsValid()
    {
        // Arrange
        var client = _factory.CreateClient();

        var newProduct = new Product
        {
            Name = "Clavier Mecanique",
            Price = 89.50m
        };

        // Act
        var response = await client.PostAsJsonAsync(
            "/api/products",
            newProduct
        );

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var createdProduct =
            await response.Content.ReadFromJsonAsync<Product>();

        Assert.NotNull(createdProduct);
        Assert.Equal("Clavier Mecanique", createdProduct.Name);
        Assert.Equal(89.50m, createdProduct.Price);
    }

    [Fact]
    public async Task GetAllProducts_ReturnsOkAndProductList()
    {
        // Arrange
        var client = _factory.CreateClient();

        var newProduct = new Product
        {
            Name = "Ecran 27 pouces",
            Price = 250.00m
        };

        // Act - Ajouter un produit
        var postResponse = await client.PostAsJsonAsync(
            "/api/products",
            newProduct
        );

        // Vérifier que le produit a bien été créé
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        // Act - Récupérer la liste des produits
        var response = await client.GetAsync("/api/products");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var products =
            await response.Content.ReadFromJsonAsync<List<Product>>();

        Assert.NotNull(products);
        Assert.NotEmpty(products);

        Assert.Contains(
            products,
            p => p.Name == "Ecran 27 pouces"
        );
    }
}
