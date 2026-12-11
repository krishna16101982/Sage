using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SageCommonLib.CompanyApi;
using Shouldly;

namespace SageUserApi.Tests.Infrastructure;

/// <summary>
/// Stands in for the i2k2 API (never the real server): answers what Reply says for each page (by file name, e.g.
/// "AuthenticationUserLogin.php") and keeps every JSON body it was sent, with the page.
/// </summary>
public sealed class I2k2Stub : HttpMessageHandler
{
    public Func<string, JsonElement, (HttpStatusCode, string)> Reply { get; set; } = (_, _) => (HttpStatusCode.OK, "{}");
    public List<(string page, JsonElement json)> Requests { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        string sentBody = await request.Content!.ReadAsStringAsync(ct);
        request.Content.Headers.ContentType?.MediaType.ShouldBe("application/json"); // the raw JSON, as the live server takes it
        JsonElement json = JsonDocument.Parse(sentBody).RootElement.Clone();
        string page = request.RequestUri!.Segments[^1];
        lock (Requests) Requests.Add((page, json));
        var (status, body) = Reply(page, json);
        return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }

    protected override void Dispose(bool disposing) { /* shared by the factory's handlers */ }

    public static string LoginSuccess(string email) =>
        "{\"ResponseCode\":[{\"response_code\":1,\"response_msg\":\"Success\"}],\"userInfoDetails\":[{\"user_id\":\"374\",\"name\":\"testapi2\"," +
        $"\"email_address\":\"{email}\",\"login_token\":\"i2k2-secret-token\",\"is_manager\":\"No\",\"manager_id\":\"0\"}}]}}";

    public const string Refused = "{\"ResponseCode\":[{\"response_code\":0,\"response_msg\":\"Invalid username or password\"}]}";

    /// <summary>The User API signing in through i2k2 (LoginSource = CompanyApi), every i2k2 API pointed at this stub.</summary>
    public static WebApplicationFactory<Program> Factory(UserApiFixture fx, I2k2Stub stub) => fx.Factory.WithWebHostBuilder(b =>
    {
        var settings = new Dictionary<string, string?>
        {
            ["AuthSettings:LoginSource"] = "CompanyApi",
            ["CompanyApi:BaseUrl"] = "https://i2k2.test/WebApplication",
            ["CompanyApi:RequestFormat"] = "Json",
        };
        foreach (var (name, page) in new[]
        {
            ("Login", "AuthenticationUserLogin.php"), ("States", "stateDetails.php"), ("Cities", "cityDetails.php"), ("Industries", "getIndustry.php"),
            ("BusinessTypes", "getBusinessType.php"), ("CustomerTypes", "getcusomettype.php"), ("CompanyCreate", "addCompanyDetails.php"),
            ("CompanySearch", "companyDetails.php"), ("CompanyDetails", "getCompanyListDetails.php")
        })
        {
            settings[$"CompanyApi:Endpoints:{name}:Path"] = page;
            settings[$"CompanyApi:Endpoints:{name}:TokenId"] = "id-" + name;
            settings[$"CompanyApi:Endpoints:{name}:TokenPassword"] = "pw-" + name;
        }
        b.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(settings));
        b.ConfigureTestServices(s => s.AddHttpClient(CompanyApiClient.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => stub));
    });

    public static HttpClient Client(WebApplicationFactory<Program> f) =>
        f.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });
}
