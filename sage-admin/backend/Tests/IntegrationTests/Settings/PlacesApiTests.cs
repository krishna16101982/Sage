using System.Text.Json;
using SageAdminApi.Tests.Infrastructure;
using Shouldly;

namespace SageAdminApi.Tests.IntegrationTests.Settings;

/// <summary>States / union territories and their cities (DDL 059), managed under Settings: the User Panel's State and City lists.</summary>
[Collection(ApiFixture.CollectionName)]
public class PlacesApiTests
{
    private readonly ApiFixture _fx;
    public PlacesApiTests(ApiFixture fx) { _fx = fx; }

    private const string Base = "/api/admin/places";

    private async Task<string> TokenAsync(params string[] permissions)
    {
        var u = await TestData.CreateUserAsync(_fx.Db);
        if (permissions.Length > 0) await TestData.AssignGroupAsync(_fx.Db, u, permissions);
        return (await AuthHttp.LoginAsync(_fx.CreateClient(), u.Username, u.Password)).AccessToken!;
    }

    private Task<ApiResult> Call(HttpMethod m, string url, string? token, object? body = null)
        => AuthHttp.SendAsync(_fx.CreateClient(), m, url, body, token);

    private static string Unique(string prefix) => prefix + Guid.NewGuid().ToString("N")[..8];

    private async Task<int> StateIdAsync(string token, string name)
    {
        var states = await Call(HttpMethod.Get, $"{Base}/states", token);
        return states.Data.EnumerateArray().Single(s => s.GetProperty("name").GetString() == name).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task States_AreSeeded_NeedSettingView_AndChangesNeedSettingEdit()
    {
        (await Call(HttpMethod.Get, $"{Base}/states", null)).Status.ShouldBe(401);
        (await Call(HttpMethod.Get, $"{Base}/states", await TokenAsync("Customer.View"))).Status.ShouldBe(403);
        var viewer = await TokenAsync("Setting.View");
        var states = await Call(HttpMethod.Get, $"{Base}/states", viewer);
        states.Status.ShouldBe(200, states.Root.ToString());
        var names = states.Data.EnumerateArray().Select(s => s.GetProperty("name").GetString()).ToList();
        foreach (var seeded in new[] { "Maharashtra", "Delhi", "Uttar Pradesh", "Tamil Nadu", "Ladakh", "Puducherry" }) names.ShouldContain(seeded);
        names.Count.ShouldBeGreaterThanOrEqualTo(36);
        var maharashtra = states.Data.EnumerateArray().Single(s => s.GetProperty("name").GetString() == "Maharashtra");
        maharashtra.GetProperty("activeCityCount").GetInt32().ShouldBeGreaterThan(10);

        (await Call(HttpMethod.Post, $"{Base}/states", viewer, new { name = Unique("State ") })).Status.ShouldBe(403);
        (await Call(HttpMethod.Post, $"{Base}/cities", viewer, new { stateId = 1, name = Unique("City ") })).Status.ShouldBe(403);
    }

    [Fact]
    public async Task States_AreAdded_Renamed_TurnedOff_AndNamesStayUnique()
    {
        var token = await TokenAsync("Setting.View", "Setting.Edit");
        (await Call(HttpMethod.Post, $"{Base}/states", token, new { name = "" })).Status.ShouldBe(400);
        (await Call(HttpMethod.Post, $"{Base}/states", token, new { name = "Maharashtra" })).Status.ShouldBe(409);

        string name = Unique("State ");
        var created = await Call(HttpMethod.Post, $"{Base}/states", token, new { name, sortOrder = 5 });
        created.Status.ShouldBe(201, created.Root.ToString());
        int id = created.Data.GetProperty("id").GetInt32();
        created.Data.GetProperty("isActive").GetBoolean().ShouldBeTrue();
        created.Data.GetProperty("cityCount").GetInt32().ShouldBe(0);

        string renamed = name + " X";
        var off = await Call(HttpMethod.Put, $"{Base}/states/{id}", token, new { name = renamed, sortOrder = 5, isActive = false });
        off.Status.ShouldBe(200, off.Root.ToString());
        off.Data.GetProperty("name").GetString().ShouldBe(renamed);
        off.Data.GetProperty("isActive").GetBoolean().ShouldBeFalse();
        (await Call(HttpMethod.Put, $"{Base}/states/999999", token, new { name = Unique("S ") })).Status.ShouldBe(404);

        // A state that is off takes no new cities.
        (await Call(HttpMethod.Post, $"{Base}/cities", token, new { stateId = id, name = Unique("City ") })).Status.ShouldBe(400);
    }

    [Fact]
    public async Task Cities_AreAddedToAState_UniqueWithinIt_PagedAndFiltered()
    {
        var token = await TokenAsync("Setting.View", "Setting.Edit");
        int goa = await StateIdAsync(token, "Goa");
        int kerala = await StateIdAsync(token, "Kerala");

        (await Call(HttpMethod.Post, $"{Base}/cities", token, new { stateId = 0, name = "X" })).Status.ShouldBe(400);
        (await Call(HttpMethod.Post, $"{Base}/cities", token, new { stateId = goa, name = "Panaji" })).Status.ShouldBe(409);

        string name = Unique("Town ");
        var created = await Call(HttpMethod.Post, $"{Base}/cities", token, new { stateId = goa, name });
        created.Status.ShouldBe(201, created.Root.ToString());
        int id = created.Data.GetProperty("id").GetInt32();
        created.Data.GetProperty("stateName").GetString().ShouldBe("Goa");
        // The same name in another state is fine.
        (await Call(HttpMethod.Post, $"{Base}/cities", token, new { stateId = kerala, name })).Status.ShouldBe(201);

        var page = await Call(HttpMethod.Get, $"{Base}/cities?stateId={goa}&search={Uri.EscapeDataString(name)}", token);
        page.Status.ShouldBe(200, page.Root.ToString());
        page.Data.GetProperty("totalCount").GetInt32().ShouldBe(1);
        page.Data.GetProperty("items")[0].GetProperty("id").GetInt32().ShouldBe(id);

        var all = await Call(HttpMethod.Get, $"{Base}/cities?stateId={goa}&pageSize=2&page=1", token);
        all.Data.GetProperty("items").GetArrayLength().ShouldBe(2);
        all.Data.GetProperty("totalCount").GetInt32().ShouldBeGreaterThan(2);
        all.Data.GetProperty("items").EnumerateArray().ShouldAllBe(c => c.GetProperty("stateName").GetString() == "Goa");

        var off = await Call(HttpMethod.Put, $"{Base}/cities/{id}", token, new { stateId = goa, name, isActive = false });
        off.Status.ShouldBe(200, off.Root.ToString());
        off.Data.GetProperty("isActive").GetBoolean().ShouldBeFalse();
        var inactive = await Call(HttpMethod.Get, $"{Base}/cities?stateId={goa}&status=Inactive&search={Uri.EscapeDataString(name)}", token);
        inactive.Data.GetProperty("totalCount").GetInt32().ShouldBe(1);
        (await Call(HttpMethod.Put, $"{Base}/cities/999999", token, new { stateId = goa, name = "Y" })).Status.ShouldBe(404);
    }
}
