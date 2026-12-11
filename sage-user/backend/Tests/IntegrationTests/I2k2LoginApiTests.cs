using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SageCommonLib.CompanyApi;
using SageUserApi.Tests.Infrastructure;
using Shouldly;

namespace SageUserApi.Tests.IntegrationTests;

/// <summary>
/// AuthSettings:LoginSource = CompanyApi: the sales user signs in with their i2k2 email and password, checked by the i2k2
/// login API (a stand-in server here, never the real one), and must also be an active Sage sales user with that email.
/// </summary>
[Collection(UserApiFixture.CollectionName)]
public class I2k2LoginApiTests
{
    private readonly UserApiFixture _fx;
    public I2k2LoginApiTests(UserApiFixture fx) { _fx = fx; }

    /// <summary>The i2k2 login API: answers what Reply says and keeps every json_request it was sent.</summary>
    private sealed class I2k2Stub : HttpMessageHandler
    {
        public Func<JsonElement, (HttpStatusCode, string)> Reply { get; set; } = _ => (HttpStatusCode.OK, "{}");
        public List<JsonElement> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            string sentBody = await request.Content!.ReadAsStringAsync(ct);
            request.Content.Headers.ContentType?.MediaType.ShouldBe("application/json"); // the raw JSON, as the live server takes it
            JsonElement json = JsonDocument.Parse(sentBody).RootElement.Clone();
            lock (Requests) Requests.Add(json);
            var (status, body) = Reply(json);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }

        protected override void Dispose(bool disposing) { /* shared by the factory's handlers */ }
    }

    private static string Success(string email) =>
        "{\"ResponseCode\":[{\"response_code\":1,\"response_msg\":\"Success\"}],\"userInfoDetails\":[{\"user_id\":\"374\",\"name\":\"testapi2\"," +
        $"\"email_address\":\"{email}\",\"login_token\":\"i2k2-secret-token\",\"is_manager\":\"No\",\"manager_id\":\"0\"}}]}}";

    private const string Refused = "{\"ResponseCode\":[{\"response_code\":0,\"response_msg\":\"Invalid username or password\"}]}";

    private static WebApplicationFactory<Program> I2k2Factory(UserApiFixture fx, I2k2Stub stub) => fx.Factory.WithWebHostBuilder(b =>
    {
        b.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AuthSettings:LoginSource"] = "CompanyApi",
            ["CompanyApi:BaseUrl"] = "https://i2k2.test/WebApplication",
            ["CompanyApi:Endpoints:Login:Path"] = "AuthenticationUserLogin.php",
            ["CompanyApi:Endpoints:Login:TokenId"] = "111",
            ["CompanyApi:Endpoints:Login:TokenPassword"] = "TP",
        }));
        b.ConfigureTestServices(s => s.AddHttpClient(CompanyApiClient.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => stub));
    });

    private static HttpClient Client(WebApplicationFactory<Program> f) =>
        f.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });

    private static string EmailOf(SalesUserRow u) => $"{u.Username}@sales.example.com";

    [Fact]
    public async Task Database_OffersChangePassword()
    {
        var options = await UserHttp.SendAsync(_fx.CreateClient(), HttpMethod.Get, "/api/user/auth/options");
        options.Status.ShouldBe(200);
        options.Data.GetProperty("loginSource").GetString().ShouldBe("Database");
        options.Data.GetProperty("canChangePassword").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task I2k2_ChecksThePassword_KeepsTheTokenOnTheServer_AndSaysWhyItCannot()
    {
        var stub = new I2k2Stub();
        await using var factory = I2k2Factory(_fx, stub);
        var c = Client(factory);

        // The sign-in page is told to ask for the i2k2 login, without change / forgot password.
        var options = await UserHttp.SendAsync(c, HttpMethod.Get, "/api/user/auth/options");
        options.Data.GetProperty("loginSource").GetString().ShouldBe("CompanyApi");
        options.Data.GetProperty("canChangePassword").GetBoolean().ShouldBeFalse();

        var user = await SalesData.CreateAsync(_fx.Db, "SalesPerson", mustChangePassword: true);
        string email = EmailOf(user);

        // i2k2 accepts: signed in to Sage; the i2k2 password and token never come back to the browser.
        stub.Reply = _ => (HttpStatusCode.OK, Success(email));
        var ok = await UserHttp.LoginAsync(c, email, "i2k2-password");
        ok.Status.ShouldBe(200, ok.Root.ToString());
        ok.AccessToken.ShouldNotBeNullOrEmpty();
        ok.RefreshCookie.ShouldNotBeNull();
        ok.Data.GetProperty("user").GetProperty("mustChangePassword").GetBoolean().ShouldBeFalse(); // changed in i2k2, not here
        ok.Root.ToString().ShouldNotContain("i2k2-secret-token");
        var sent = stub.Requests.Last();
        sent.GetProperty("username").GetString().ShouldBe(email);
        sent.GetProperty("password").GetString().ShouldBe("i2k2-password");
        sent.GetProperty("tokenid").GetString().ShouldBe("111");
        sent.TryGetProperty("hashkey", out _).ShouldBeFalse();

        // Sage's own password does not work: i2k2 decides.
        stub.Reply = _ => (HttpStatusCode.OK, Refused);
        var refused = await UserHttp.LoginAsync(c, email, SalesData.Password);
        refused.Status.ShouldBe(401);
        refused.FirstMessage.ShouldBe("Invalid username or password.");
        (await _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.SalesUserLoginHistories WHERE SalesUserId = @id AND IsSuccess = 0 AND FailureReason = 'BadPassword'",
            new[] { TestDb.P("@id", user.Id) })).ShouldBe(1);

        // An i2k2 account with another email is not this Sage user.
        stub.Reply = _ => (HttpStatusCode.OK, Success("someone.else@example.com"));
        (await UserHttp.LoginAsync(c, email, "i2k2-password")).Status.ShouldBe(401);

        // No Sage sales user with that email: i2k2 is not even asked.
        int calls = stub.Requests.Count;
        (await UserHttp.LoginAsync(c, "nobody-" + Guid.NewGuid().ToString("N")[..8] + "@example.com", "x")).Status.ShouldBe(401);
        stub.Requests.Count.ShouldBe(calls);

        // i2k2 not answering properly (wrong address): 503 with a plain message, not "wrong password".
        stub.Reply = _ => (HttpStatusCode.NotFound, "<html>Not Found</html>");
        var down = await UserHttp.LoginAsync(c, email, "i2k2-password");
        down.Status.ShouldBe(503);
        down.FirstMessage.ShouldContain("i2k2");

        // Passwords are managed in i2k2.
        stub.Reply = _ => (HttpStatusCode.OK, Success(email));
        var again = await UserHttp.LoginAsync(c, email, "i2k2-password");
        again.Status.ShouldBe(200);
        var change = await UserHttp.SendAsync(c, HttpMethod.Post, "/api/user/auth/change-password",
            new { currentPassword = "a", newPassword = "N3w#Passw0rd!", confirmPassword = "N3w#Passw0rd!" }, again.AccessToken);
        change.Status.ShouldBe(400);
        change.FirstMessage.ShouldContain("i2k2");
        (await UserHttp.SendAsync(c, HttpMethod.Post, "/api/user/auth/forgot-password", new { email })).Status.ShouldBe(400);

        // The session works like any other: refresh and log out.
        var refreshed = await UserHttp.SendAsync(c, HttpMethod.Post, "/api/user/auth/refresh-token", null, null, again.RefreshCookie);
        refreshed.Status.ShouldBe(200);
        (await UserHttp.SendAsync(c, HttpMethod.Post, "/api/user/auth/logout", null, null, refreshed.RefreshCookie)).Status.ShouldBe(200);
    }
}
