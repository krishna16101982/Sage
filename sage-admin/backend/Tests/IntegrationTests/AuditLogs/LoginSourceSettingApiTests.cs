using SageAdminApi.Tests.Infrastructure;
using Shouldly;

namespace SageAdminApi.Tests.IntegrationTests.AuditLogs;

/// <summary>Settings > User Panel: "User Panel sign-in" is Sage's database or the i2k2 company API, nothing else.</summary>
[Collection(ApiFixture.CollectionName)]
public class LoginSourceSettingApiTests
{
    private readonly ApiFixture _fx;
    public LoginSourceSettingApiTests(ApiFixture fx) { _fx = fx; }

    private const string Url = "/api/admin/settings/Auth.LoginSource";

    private async Task<string> TokenAsync(params string[] permissions)
    {
        var u = await TestData.CreateUserAsync(_fx.Db);
        await TestData.AssignGroupAsync(_fx.Db, u, permissions);
        return (await AuthHttp.LoginAsync(_fx.CreateClient(), u.Username, u.Password)).AccessToken!;
    }

    private Task<ApiResult> Call(HttpMethod m, string url, string token, object? body = null)
        => AuthHttp.SendAsync(_fx.CreateClient(), m, url, body, token);

    [Fact]
    public async Task UserPanelSignIn_IsDatabaseOrCompanyApi_AndCanBeChangedAnyTime()
    {
        var token = await TokenAsync("Setting.View", "Setting.Edit");
        var list = await Call(HttpMethod.Get, "/api/admin/settings", token);
        var setting = list.Data.EnumerateArray().Single(s => s.GetProperty("key").GetString() == "Auth.LoginSource");
        setting.GetProperty("value").GetString().ShouldBe("Database");
        setting.GetProperty("category").GetString().ShouldBe("User Panel");
        setting.GetProperty("pattern").GetString().ShouldBe("^(Database|CompanyApi)$");

        try
        {
            (await Call(HttpMethod.Put, Url, token, new { value = "Ldap" })).Status.ShouldBe(400);
            (await Call(HttpMethod.Put, Url, token, new { value = "" })).Status.ShouldBe(400);
            var api = await Call(HttpMethod.Put, Url, token, new { value = "CompanyApi" });
            api.Status.ShouldBe(200, api.Root.ToString());
            var back = await Call(HttpMethod.Put, Url, token, new { value = "Database" });
            back.Status.ShouldBe(200, back.Root.ToString());
        }
        finally
        {
            await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.Settings SET SettingValue = N'Database' WHERE SettingKey = 'Auth.LoginSource'", null);
        }
    }
}
