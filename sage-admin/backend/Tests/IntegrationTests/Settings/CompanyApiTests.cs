using System.Net;
using System.Text.Json;
using SageAdminApi.Tests.Infrastructure;
using Shouldly;

namespace SageAdminApi.Tests.IntegrationTests.Settings;

/// <summary>The company API login check (GET api/admin/company-api/check), against a stand-in server (never the real one).</summary>
[Collection(ApiFixture.CollectionName)]
public class CompanyApiTests
{
    private readonly ApiFixture _fx;
    public CompanyApiTests(ApiFixture fx) { _fx = fx; }

    private const string Url = "/api/admin/company-api/check";

    private async Task<string> TokenAsync(params string[] permissions)
    {
        var u = await TestData.CreateUserAsync(_fx.Db);
        if (permissions.Length > 0) await TestData.AssignGroupAsync(_fx.Db, u, permissions);
        return (await AuthHttp.LoginAsync(_fx.CreateClient(), u.Username, u.Password)).AccessToken!;
    }

    private Task<ApiResult> Check(string? token) => AuthHttp.SendAsync(_fx.CreateClient(), HttpMethod.Get, Url, null, token);

    [Fact]
    public async Task Check_LogsIn_AndSaysWhyWhenItCannot()
    {
        (await Check(null)).Status.ShouldBe(401);
        (await Check(await TokenAsync("Customer.View"))).Status.ShouldBe(403);
        var token = await TokenAsync("Setting.View");
        try
        {
            // Logged in: who Sage is on the company API; the login token never leaves the server.
            _fx.CompanyApi.Requests.Clear();
            var ok = await Check(token);
            ok.Status.ShouldBe(200, ok.Root.ToString());
            ok.Data.GetProperty("connected").GetBoolean().ShouldBeTrue();
            ok.Data.GetProperty("userId").GetString().ShouldBe("374");
            ok.Data.GetProperty("name").GetString().ShouldBe("testapi2");
            ok.Root.ToString().ShouldNotContain("stub-token");
            var (url, json) = _fx.CompanyApi.Requests.Single();
            url!.ToString().ShouldBe("https://company-api.test/WebApplication/AuthenticationUserLogin.php");
            using (var sent = JsonDocument.Parse(json))
            {
                sent.RootElement.GetProperty("tokenid").GetString().ShouldBe("111");
                sent.RootElement.GetProperty("username").GetString().ShouldBe("sage@company-api.test");
                sent.RootElement.TryGetProperty("hashkey", out _).ShouldBeFalse();
            }

            // Refused by the API: its message.
            _fx.CompanyApi.Reply = _ => (HttpStatusCode.OK, "{\"ResponseCode\":[{\"response_code\":0,\"response_msg\":\"Invalid username or password\"}]}");
            var refused = await Check(token);
            refused.Status.ShouldBe(200);
            refused.Data.GetProperty("connected").GetBoolean().ShouldBeFalse();
            refused.Data.GetProperty("responseCode").GetInt32().ShouldBe(0);
            refused.Data.GetProperty("message").GetString()!.ShouldContain("Invalid username or password");

            // Wrong address.
            _fx.CompanyApi.Reply = _ => (HttpStatusCode.NotFound, "<html>Not Found</html>");
            var missing = await Check(token);
            missing.Data.GetProperty("connected").GetBoolean().ShouldBeFalse();
            missing.Data.GetProperty("httpStatus").GetInt32().ShouldBe(404);
        }
        finally
        {
            _fx.CompanyApi.Reply = _ => (HttpStatusCode.OK, CompanyApiStub.LoginSuccess);
        }
    }
}
