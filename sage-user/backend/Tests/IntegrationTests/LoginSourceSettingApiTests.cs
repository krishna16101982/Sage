using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using SageUserApi.Tests.Infrastructure;
using Shouldly;

namespace SageUserApi.Tests.IntegrationTests;

/// <summary>
/// The sign-in source comes from Admin Panel > Settings > User Panel sign-in (dbo.Settings Auth.LoginSource) and changes
/// without a restart; a User API whose settings file sets AuthSettings:LoginSource keeps that value instead.
/// </summary>
[Collection(UserApiFixture.CollectionName)]
public class LoginSourceSettingApiTests
{
    private readonly UserApiFixture _fx;
    public LoginSourceSettingApiTests(UserApiFixture fx) { _fx = fx; }

    /// <summary>The User API with no LoginSource in its settings file (the setting decides), read every time.</summary>
    private WebApplicationFactory<Program> FromSettingFactory() => _fx.Factory.WithWebHostBuilder(b =>
        b.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AuthSettings:LoginSource"] = "",
            ["AuthSettings:LoginSourceCacheSeconds"] = "0",
        })));

    private Task SetAsync(string value) => _fx.Db.ExecuteNonQueryAsync(
        "UPDATE dbo.Settings SET SettingValue = @v WHERE SettingKey = 'Auth.LoginSource'", new[] { TestDb.P("@v", value) });

    private static async Task<(string source, bool canChange)> OptionsAsync(HttpClient c)
    {
        var r = await UserHttp.SendAsync(c, HttpMethod.Get, "/api/user/auth/options");
        r.Status.ShouldBe(200, r.Root.ToString());
        return (r.Data.GetProperty("loginSource").GetString()!, r.Data.GetProperty("canChangePassword").GetBoolean());
    }

    [Fact]
    public async Task TheAdminSetting_Decides_AndAChangeAppliesWithoutARestart()
    {
        using var factory = FromSettingFactory();
        var client = factory.CreateClient();
        try
        {
            await SetAsync("Database");
            (await OptionsAsync(client)).ShouldBe(("Database", true));

            await SetAsync("CompanyApi");
            (await OptionsAsync(client)).ShouldBe(("CompanyApi", false));

            // An unknown value means Sage's database.
            await SetAsync("Something");
            (await OptionsAsync(client)).ShouldBe(("Database", true));
        }
        finally
        {
            await SetAsync("Database");
        }
    }

    [Fact]
    public async Task TheServersSettingsFile_WinsOverTheAdminSetting()
    {
        try
        {
            await SetAsync("CompanyApi");
            // The shared test API sets AuthSettings:LoginSource = Database in its settings.
            (await OptionsAsync(_fx.CreateClient())).ShouldBe(("Database", true));
        }
        finally
        {
            await SetAsync("Database");
        }
    }
}
