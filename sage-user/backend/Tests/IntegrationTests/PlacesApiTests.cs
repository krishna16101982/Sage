using System.Text.Json;
using SageUserApi.Tests.Infrastructure;
using Shouldly;

namespace SageUserApi.Tests.IntegrationTests;

/// <summary>
/// Sign-in from Sage's own database: Add company picks State and City from the lists of Admin Panel > Settings > States and
/// cities (DDL 059), and the API accepts only those values (a saved company keeps its old ones until they change).
/// </summary>
[Collection(UserApiFixture.CollectionName)]
public class PlacesApiTests
{
    private readonly UserApiFixture _fx;
    public PlacesApiTests(UserApiFixture fx) { _fx = fx; }

    private const string Api = "/api/user";
    private Task<ApiResult> Call(HttpMethod m, string url, object? body = null, string? bearer = null)
        => UserHttp.SendAsync(_fx.CreateClient(), m, url, body, bearer);

    private async Task<string> TokenAsync()
    {
        var u = await SalesData.CreateAsync(_fx.Db);
        return (await UserHttp.LoginAsync(_fx.CreateClient(), u.Username, u.Password)).AccessToken!;
    }

    private static string Unique(string prefix) => $"{prefix}{Guid.NewGuid():N}"[..20];

    private static string[] Messages(ApiResult r) => r.Root.GetProperty("message").EnumerateArray().Select(m => m.GetString()!).ToArray();

    [Fact]
    public async Task States_AndTheCitiesOfAState_AreListed_ForSignedInUsers()
    {
        (await Call(HttpMethod.Get, $"{Api}/places/states")).Status.ShouldBe(401);
        var token = await TokenAsync();
        var states = await Call(HttpMethod.Get, $"{Api}/places/states", bearer: token);
        states.Status.ShouldBe(200, states.Root.ToString());
        var maharashtra = states.Data.EnumerateArray().Single(s => s.GetProperty("name").GetString() == "Maharashtra");

        var cities = await Call(HttpMethod.Get, $"{Api}/places/states/{maharashtra.GetProperty("id").GetInt32()}/cities", bearer: token);
        cities.Status.ShouldBe(200, cities.Root.ToString());
        var names = cities.Data.EnumerateArray().Select(c => c.GetProperty("name").GetString()).ToList();
        names.ShouldContain("Pune");
        names.ShouldContain("Mumbai");
        names.ShouldNotContain("Chennai");
        names.ShouldBe(names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList());

        // A city that is off is not offered.
        await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.Cities SET IsActive = 0 WHERE Name = N'Akola'", null);
        var after = await Call(HttpMethod.Get, $"{Api}/places/states/{maharashtra.GetProperty("id").GetInt32()}/cities", bearer: token);
        after.Data.EnumerateArray().Select(c => c.GetProperty("name").GetString()).ShouldNotContain("Akola");
    }

    [Fact]
    public async Task AddCompany_TakesOnlyAStateAndACityOfItFromTheLists_SpelledAsTheListsSpellThem()
    {
        var token = await TokenAsync();

        var noState = await Call(HttpMethod.Post, $"{Api}/customers", new { name = Unique("Place Co "), city = "Pune" }, token);
        noState.Status.ShouldBe(400);
        Messages(noState).ShouldContain("Choose the state from the list.");

        var unknownState = await Call(HttpMethod.Post, $"{Api}/customers", new { name = Unique("Place Co "), state = "Atlantis", city = "Pune" }, token);
        unknownState.Status.ShouldBe(400);
        Messages(unknownState).ShouldContain("Choose the state from the list.");

        var wrongCity = await Call(HttpMethod.Post, $"{Api}/customers", new { name = Unique("Place Co "), state = "Maharashtra", city = "Chennai" }, token);
        wrongCity.Status.ShouldBe(400);
        Messages(wrongCity).ShouldContain(m => m.StartsWith("Choose the city from the list of Maharashtra."));

        var ok = await Call(HttpMethod.Post, $"{Api}/customers", new { name = Unique("Place Co "), state = "  maharashtra ", city = "pune" }, token);
        ok.Status.ShouldBe(201, ok.Root.ToString());
        ok.Data.GetProperty("state").GetString().ShouldBe("Maharashtra");
        ok.Data.GetProperty("city").GetString().ShouldBe("Pune");
    }

    [Fact]
    public async Task EditCompany_KeepsAnOldStateAndCity_ButANewOneMustBeInTheLists()
    {
        var token = await TokenAsync();
        var created = await Call(HttpMethod.Post, $"{Api}/customers", new { name = Unique("Old Place "), state = "Karnataka", city = "Mysuru" }, token);
        created.Status.ShouldBe(201, created.Root.ToString());
        var id = created.Data.GetProperty("id").GetString();
        // A company saved before the lists (or with a city that was turned off since) keeps its names when edited.
        await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.Customers SET City = N'Old Town' WHERE PublicId = @id", new[] { TestDb.P("@id", Guid.Parse(id!)) });

        var kept = await Call(HttpMethod.Put, $"{Api}/customers/{id}", new { state = "Karnataka", city = "Old Town", contactPerson = "Ravi" }, token);
        kept.Status.ShouldBe(200, kept.Root.ToString());
        kept.Data.GetProperty("city").GetString().ShouldBe("Old Town");

        var changedWrong = await Call(HttpMethod.Put, $"{Api}/customers/{id}", new { state = "Karnataka", city = "New Town" }, token);
        changedWrong.Status.ShouldBe(400);
        Messages(changedWrong).ShouldContain(m => m.StartsWith("Choose the city from the list of Karnataka."));

        var changed = await Call(HttpMethod.Put, $"{Api}/customers/{id}", new { state = "Karnataka", city = "Bengaluru" }, token);
        changed.Status.ShouldBe(200, changed.Root.ToString());
        changed.Data.GetProperty("city").GetString().ShouldBe("Bengaluru");
    }
}
