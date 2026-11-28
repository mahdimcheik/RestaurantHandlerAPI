using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RestaurantHandler.IntegrationTests;

/// <summary>Guide allergènes (US-E02-8) : saisie par produit au back-office, lecture sur la carte publique.</summary>
[Collection(ApiCollection.Name)]
public class AllergenApiTests(ApiFixture api) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await api.ResetRestaurantAsync();
        await api.WithDbAsync(db => db.Products.ExecuteUpdateAsync(s => s
            .SetProperty(p => p.Allergens, new List<Models.Allergen>())
            .SetProperty(p => p.AllergensUpdatedAt, (DateTimeOffset?)null)));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<JsonElement> OkDataAsync(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ApiFixture.Json);
        return body.GetProperty("data");
    }

    private static JsonElement PublicProduct(JsonElement card, Guid id) =>
        card.GetProperty("categories").EnumerateArray()
            .SelectMany(c => c.GetProperty("products").EnumerateArray())
            .Single(p => p.GetProperty("id").GetGuid() == id);

    private static string[] Allergens(JsonElement product) =>
        product.GetProperty("allergens").EnumerateArray().Select(a => a.GetString()!).ToArray();

    [Fact]
    public async Task Le_guide_rempli_au_back_office_est_lu_sur_la_carte()
    {
        var manager = await api.ManagerAsync();
        var body = new
        {
            products = new object[]
            {
                new { productId = api.Menu.Classic, allergens = new[] { "Milk", "Gluten", "Milk" } },
            },
        };

        var saved = await OkDataAsync(await manager.PutAsJsonAsync("/manage/products/allergens", body, ApiFixture.Json));
        var classic = saved.EnumerateArray().Single(p => p.GetProperty("id").GetGuid() == api.Menu.Classic);
        Assert.Equal(["Gluten", "Milk"], Allergens(classic));
        Assert.NotEqual(JsonValueKind.Null, classic.GetProperty("allergensUpdatedAt").ValueKind);

        var (client, _) = await api.NewClientAsync();
        var card = await OkDataAsync(await client.GetAsync("/menu"));
        var publicClassic = PublicProduct(card, api.Menu.Classic);
        Assert.Equal(["Gluten", "Milk"], Allergens(publicClassic));
        Assert.True(publicClassic.GetProperty("allergensKnown").GetBoolean());

        var cola = PublicProduct(card, api.Menu.Cola);
        Assert.Empty(Allergens(cola));
        Assert.False(cola.GetProperty("allergensKnown").GetBoolean());
    }

    [Fact]
    public async Task Une_liste_vide_renseigne_le_produit_sans_allergene()
    {
        var manager = await api.ManagerAsync();
        var body = new { products = new object[] { new { productId = api.Menu.Cola, allergens = Array.Empty<string>() } } };
        await OkDataAsync(await manager.PutAsJsonAsync("/manage/products/allergens", body, ApiFixture.Json));

        var card = await OkDataAsync(await manager.GetAsync("/menu"));
        var cola = PublicProduct(card, api.Menu.Cola);
        Assert.Empty(Allergens(cola));
        Assert.True(cola.GetProperty("allergensKnown").GetBoolean());
    }

    [Fact]
    public async Task Produit_inconnu_ou_doublon_refuses()
    {
        var manager = await api.ManagerAsync();
        var unknown = new { products = new object[] { new { productId = Guid.NewGuid(), allergens = new[] { "Eggs" } } } };
        Assert.Equal(HttpStatusCode.BadRequest,
            (await manager.PutAsJsonAsync("/manage/products/allergens", unknown, ApiFixture.Json)).StatusCode);

        var twice = new
        {
            products = new object[]
            {
                new { productId = api.Menu.Cola, allergens = Array.Empty<string>() },
                new { productId = api.Menu.Cola, allergens = new[] { "Eggs" } },
            },
        };
        Assert.Equal(HttpStatusCode.BadRequest,
            (await manager.PutAsJsonAsync("/manage/products/allergens", twice, ApiFixture.Json)).StatusCode);

        var stored = await api.WithDbAsync(db => db.Products.AsNoTracking().SingleAsync(p => p.Id == api.Menu.Cola));
        Assert.Null(stored.AllergensUpdatedAt);
    }

    [Fact]
    public async Task Reserve_au_manager()
    {
        var (client, _) = await api.NewClientAsync();
        var body = new { products = new object[] { new { productId = api.Menu.Cola, allergens = new[] { "Eggs" } } } };
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.PutAsJsonAsync("/manage/products/allergens", body, ApiFixture.Json)).StatusCode);
    }
}
