using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SageCommonLib.CompanyApi;
using Shouldly;

namespace SageCommonLib.Tests.CompanyApi;

/// <summary>The company API client's login: the request it sends, reading the answer, reuse and errors (a fake server).</summary>
public class CompanyApiClientTests
{
    private const string Success =
        "{\"ResponseCode\":[{\"response_code\":1,\"response_msg\":\"Success\"}],\"userInfoDetails\":[{\"user_id\":\"374\",\"name\":\"testapi2\"," +
        "\"email_address\":\"test@example.com\",\"login_token\":\"token-1\",\"is_manager\":\"No\",\"manager_id\":\"0\"}]}";

    private sealed class FakeServer : HttpMessageHandler
    {
        public Func<(HttpStatusCode, string)> Reply { get; set; } = () => (HttpStatusCode.OK, Success);
        public List<(HttpMethod method, Uri? url, string form)> Requests { get; } = new();
        public List<string?> ContentTypes { get; } = new();
        public List<string?> FullContentTypes { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            ContentTypes.Add(request.Content?.Headers.ContentType?.MediaType);
            FullContentTypes.Add(request.Content?.Headers.ContentType?.ToString());
            Requests.Add((request.Method, request.RequestUri, request.Content == null ? "" : await request.Content.ReadAsStringAsync(ct)));
            var (status, body) = Reply();
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class Monitor(CompanyApiSettings value) : IOptionsMonitor<CompanyApiSettings>
    {
        public CompanyApiSettings CurrentValue => value;
        public CompanyApiSettings Get(string? name) => value;
        public IDisposable? OnChange(Action<CompanyApiSettings, string?> listener) => null;
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static CompanyApiSettings Settings() => new()
    {
        BaseUrl = "https://api.example.com/WebApplication/",
        Username = " sage@example.com ",
        Password = " secret ",
        LoginTokenMinutes = 30,
        Endpoints = { ["Login"] = new CompanyApiEndpoint { Path = "AuthenticationUserLogin.php", TokenId = " 111 ", TokenPassword = " TP " } }
    };

    private static (CompanyApiClient client, FakeServer server, Clock clock) Make(CompanyApiSettings? settings = null)
    {
        var server = new FakeServer();
        var clock = new Clock();
        return (new CompanyApiClient(new Factory(server), new Monitor(settings ?? Settings()), clock), server, clock);
    }

    [Fact]
    public async Task Login_PostsTheJsonBody_WithoutHashkey_AndReadsTheUser()
    {
        var (client, server, _) = Make();
        var login = await client.LoginAsync();

        login.UserId.ShouldBe("374");
        login.Name.ShouldBe("testapi2");
        login.Email.ShouldBe("test@example.com");
        login.LoginToken.ShouldBe("token-1");
        login.IsManager.ShouldBeFalse();
        login.ManagerId.ShouldBe("0");

        var (method, url, form) = server.Requests.Single();
        method.ShouldBe(HttpMethod.Post);
        url!.ToString().ShouldBe("https://api.example.com/WebApplication/AuthenticationUserLogin.php");
        server.ContentTypes.Single().ShouldBe("application/json"); // the raw JSON, as the live server takes it
        using var sent = JsonDocument.Parse(form);
        sent.RootElement.EnumerateObject().Select(p => p.Name).ShouldBe(new[] { "type", "tokenid", "tokenpassword", "username", "password" });
        sent.RootElement.GetProperty("tokenid").GetString().ShouldBe("111");          // spaces trimmed
        sent.RootElement.GetProperty("username").GetString().ShouldBe("sage@example.com");
        sent.RootElement.GetProperty("password").GetString().ShouldBe("secret");
    }

    [Fact]
    public async Task RequestFormat_Form_SendsTheJsonRequestField()
    {
        var settings = Settings();
        settings.RequestFormat = "Form";
        var (client, server, _) = Make(settings);
        await client.LoginAsync();

        server.ContentTypes.Single().ShouldBe("application/x-www-form-urlencoded");
        string form = server.Requests.Single().form;
        form.ShouldStartWith("json_request=");
        using var sent = JsonDocument.Parse(WebUtility.UrlDecode(form["json_request=".Length..]));
        sent.RootElement.GetProperty("tokenid").GetString().ShouldBe("111");
    }

    private const string States = "{\"ResponseCode\":[{\"response_code\":1}],\"stateInfoDetails\":[{\"state_id\":\"9\",\"state_name\":\"UTTAR PRADESH\"}]}";

    private static CompanyApiSettings WithListApis()
    {
        var s = Settings();
        s.Endpoints["States"] = new CompanyApiEndpoint { Path = "stateDetails.php", TokenId = "2", TokenPassword = "S" };
        s.Endpoints["Industries"] = new CompanyApiEndpoint { Path = "getIndustry.php", TokenId = "4", TokenPassword = "I" };
        s.Endpoints["CompanyCreate"] = new CompanyApiEndpoint { Path = "addCompanyDetails.php", TokenId = "7", TokenPassword = "C" };
        s.Endpoints["CompanySearch"] = new CompanyApiEndpoint { Path = "companyDetails.php", TokenId = "5", TokenPassword = "Q" };
        s.Endpoints["CompanyDetails"] = new CompanyApiEndpoint { Path = "getCompanyListDetails.php", TokenId = "6", TokenPassword = "D" };
        return s;
    }

    [Fact]
    public async Task EveryPage_GetsThePlainJson_LikeAHandMadeRequest_TokenUnchanged()
    {
        var (client, server, _) = Make(WithListApis());
        server.Reply = () => (HttpStatusCode.OK, Success.Replace("token-1", "OL6Y/cS+Fc=="));
        var login = await client.LoginAsAsync("person@example.com", "p+w<d>'");
        server.Reply = () => (HttpStatusCode.OK, States);

        (await client.GetListAsync("States", login)).Single().Name.ShouldBe("UTTAR PRADESH");

        // Exactly the body typed in Insomnia: no + escapes, Content-Type "application/json" with nothing after it.
        server.Requests[1].form.ShouldBe("{\"type\":\"json\",\"tokenid\":\"2\",\"tokenpassword\":\"S\",\"hashkey\":\"OL6Y/cS+Fc==\",\"user_id\":\"374\"}");
        server.Requests[0].form.ShouldContain("\"password\":\"p+w<d>'\"");
        server.ContentTypes.ShouldAllBe(t => t == "application/json");
        server.FullContentTypes.ShouldAllBe(t => t == "application/json");
    }

    [Theory]
    // The usual shape: an id field and a name field.
    [InlineData("{\"ResponseCode\":[{\"response_code\":1}],\"industryDetails\":[{\"industry_id\":\"5\",\"industry_name\":\" IT \"}]}", "5", "IT")]
    // A name without "name" in its field.
    [InlineData("{\"ResponseCode\":[{\"response_code\":1}],\"data\":[{\"id\":7,\"industry\":\"Banking\"}]}", "7", "Banking")]
    // No id field: the name is the id too.
    [InlineData("{\"ResponseCode\":[{\"response_code\":1}],\"customerType\":[{\"customer_type\":\"Enterprise\"}]}", "Enterprise", "Enterprise")]
    public async Task Lists_AreRead_WhateverTheirFieldsAreCalled(string answer, string id, string name)
    {
        var (client, server, _) = Make(WithListApis());
        var login = await client.LoginAsAsync("person@example.com", "pw");
        server.Reply = () => (HttpStatusCode.OK, answer);

        var item = (await client.GetListAsync("Industries", login)).Single();
        item.Id.ShouldBe(id);
        item.Name.ShouldBe(name);
    }

    [Fact]
    public async Task Lists_ThatCannotBeRead_SayWhatWasSent()
    {
        var (client, server, _) = Make(WithListApis());
        var login = await client.LoginAsAsync("person@example.com", "pw");

        server.Reply = () => (HttpStatusCode.OK, "{\"ResponseCode\":[{\"response_code\":1}],\"rows\":[{\"code\":1,\"active\":true}]}");
        var rows = await Should.ThrowAsync<CompanyApiException>(() => client.GetListAsync("Industries", login));
        rows.Message.ShouldBe("The company API's getIndustry.php sent 1 row(s) in \"rows\" but Sage could not read a name in them (fields: code, active).");

        server.Reply = () => (HttpStatusCode.OK, "{\"ResponseCode\":[{\"response_code\":1}],\"message\":\"nothing\"}");
        var none = await Should.ThrowAsync<CompanyApiException>(() => client.GetListAsync("Industries", login));
        none.Message.ShouldBe("The company API's getIndustry.php answered without a list (it sent: ResponseCode, message).");

        server.Reply = () => (HttpStatusCode.OK, "{\"ResponseCode\":[{\"response_code\":1}],\"rows\":[]}");
        (await client.GetListAsync("Industries", login)).ShouldBeEmpty();
    }

    [Fact]
    public async Task RequestLogFolder_SavesEachCall_ToSendAgainByHand_WithoutThePassword()
    {
        string folder = Path.Combine(Path.GetTempPath(), "sage-i2k2-calls-" + Guid.NewGuid().ToString("N"));
        try
        {
            var settings = WithListApis();
            settings.RequestLogFolder = folder;
            var (client, server, _) = Make(settings);
            var login = await client.LoginAsAsync("person@example.com", "my-secret-pw");
            server.Reply = () => (HttpStatusCode.OK, "{\"ResponseCode\":[{\"response_code\":0,\"response_msg\":\"Access Denied\"}]}");
            await Should.ThrowAsync<CompanyApiException>(() => client.CreateCompanyAsync(login, new CompanyApiNewCompany { CompanyName = "O'Brien Ltd" }));

            var files = Directory.GetFiles(folder).OrderBy(f => f).ToArray();
            files.Length.ShouldBe(2);
            string loginFile = File.ReadAllText(files.Single(f => f.Contains("AuthenticationUserLogin")));
            loginFile.ShouldNotContain("my-secret-pw");
            loginFile.ShouldContain("\"password\":\"<your i2k2 password>\"");

            string add = File.ReadAllText(files.Single(f => f.Contains("addCompanyDetails")));
            add.ShouldContain("POST https://api.example.com/WebApplication/addCompanyDetails.php");
            add.ShouldContain("Content-Type: application/json");
            add.ShouldContain(server.Requests.Last().form);                 // the exact body sent
            add.ShouldContain("O'\\''Brien Ltd");                           // quoted for the curl line
            add.ShouldContain("--- Answer ---" + Environment.NewLine + "HTTP 200" + Environment.NewLine + "{\"ResponseCode\":[{\"response_code\":0,\"response_msg\":\"Access Denied\"}]}");
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    [Fact]
    public async Task ErrorPages_SayWhichPage_AndWhatItSaid_AndAddCompanyIsNeverSentTwice()
    {
        var (client, server, _) = Make(WithListApis());
        var login = await client.LoginAsAsync("person@example.com", "pw");
        server.Reply = () => (HttpStatusCode.InternalServerError, "<html><b>Fatal error</b>:  Undefined index  hashkey</html>");

        var ex = await Should.ThrowAsync<CompanyApiException>(() => client.GetListAsync("States", login));
        ex.Message.ShouldContain("stateDetails.php answered HTTP 500: Fatal error : Undefined index hashkey");
        server.Requests.Count.ShouldBe(2); // not sent again in another format

        int before = server.Requests.Count;
        var add = await Should.ThrowAsync<CompanyApiException>(() => client.CreateCompanyAsync(login, new CompanyApiNewCompany { CompanyName = "X" }));
        add.Message.ShouldContain("addCompanyDetails.php answered HTTP 500");
        server.Requests.Count.ShouldBe(before + 1);
    }

    [Fact]
    public async Task Login_IsReused_UntilItExpires()
    {
        var (client, server, clock) = Make();
        await client.LoginAsync();
        await client.LoginAsync();
        server.Requests.Count.ShouldBe(1);

        clock.Now = clock.Now.AddMinutes(31);
        server.Reply = () => (HttpStatusCode.OK, Success.Replace("token-1", "token-2"));
        (await client.LoginAsync()).LoginToken.ShouldBe("token-2");
        server.Requests.Count.ShouldBe(2);

        await client.LoginAsync(_force: true);
        server.Requests.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Refused_GivesTheApiMessage()
    {
        var (client, server, _) = Make();
        server.Reply = () => (HttpStatusCode.OK, "{\"ResponseCode\":[{\"response_code\":0,\"response_msg\":\"Invalid username or password\"}]}");
        var ex = await Should.ThrowAsync<CompanyApiException>(() => client.LoginAsync());
        ex.ResponseCode.ShouldBe(0);
        ex.Message.ShouldContain("Invalid username or password");
        ex.Message.ShouldNotContain("secret");
    }

    [Fact]
    public async Task ResponseCode_AsText_IsAccepted()
    {
        var (client, server, _) = Make();
        server.Reply = () => (HttpStatusCode.OK, Success.Replace("\"response_code\":1", "\"response_code\":\"1\""));
        (await client.LoginAsync()).UserId.ShouldBe("374");
    }

    [Theory]
    [InlineData(404, "<html>Not Found</html>", "HTTP 404")]
    [InlineData(500, "oops", "HTTP 500")]
    [InlineData(200, "<html>not json</html>", "did not answer with JSON")]
    [InlineData(200, "{\"ResponseCode\":[{\"response_code\":1,\"response_msg\":\"Success\"}]}", "without userInfoDetails")]
    [InlineData(200, "{\"ResponseCode\":[{\"response_code\":1}],\"userInfoDetails\":[{\"user_id\":\"374\"}]}", "without a login_token")]
    public async Task BadAnswers_SayWhatWentWrong(int status, string body, string expected)
    {
        var (client, server, _) = Make();
        server.Reply = () => ((HttpStatusCode)status, body);
        var ex = await Should.ThrowAsync<CompanyApiException>(() => client.LoginAsync());
        ex.Message.ShouldContain(expected);
    }

    [Fact]
    public async Task LoginAs_UsesThePersonsAccount_EveryTime_WithoutTheSharedAccount()
    {
        var settings = Settings();
        settings.Username = "";
        settings.Password = "";
        var (client, server, _) = Make(settings);
        client.IsConfigured.ShouldBeFalse();
        client.CanLogIn.ShouldBeTrue();

        (await client.LoginAsAsync(" person@example.com ", "pw")).LoginToken.ShouldBe("token-1");
        await client.LoginAsAsync("person@example.com", "pw");
        server.Requests.Count.ShouldBe(2); // never reused: each sign-in asks i2k2
        using var sent = JsonDocument.Parse(server.Requests[0].form);
        sent.RootElement.GetProperty("username").GetString().ShouldBe("person@example.com");

        (await Should.ThrowAsync<CompanyApiException>(() => client.LoginAsAsync("", "pw"))).Message.ShouldContain("username and password");
        server.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public void UserLogins_AreKeptPerPerson_UntilTheyExpire()
    {
        var clock = new Clock();
        var logins = new CompanyApiUserLogins(clock);
        var login = new CompanyApiLogin { LoginToken = "t", ExpiresAtUtc = clock.Now.UtcDateTime.AddMinutes(30) };
        logins.Set(7, login);
        logins.Get(7).ShouldBeSameAs(login);
        logins.Get(8).ShouldBeNull();

        clock.Now = clock.Now.AddMinutes(31);
        logins.Get(7).ShouldBeNull();

        logins.Set(7, new CompanyApiLogin { ExpiresAtUtc = clock.Now.UtcDateTime.AddMinutes(30) });
        logins.Remove(7);
        logins.Get(7).ShouldBeNull();
    }

    [Fact]
    public async Task NotSetUp_NeverCallsTheServer()
    {
        var settings = Settings();
        settings.Password = "";
        var (client, server, _) = Make(settings);
        client.IsConfigured.ShouldBeFalse();
        (await Should.ThrowAsync<CompanyApiException>(() => client.LoginAsync())).Message.ShouldContain("not set up");
        server.Requests.ShouldBeEmpty();
    }

    // The answers as i2k2 sends them (shortened): the search's company_name is the company, client_name the contact; the
    // details come in companyListInfoDetails.
    private const string Found =
        "{\"ResponseCode\":[{\"response_code\":1,\"response_msg\":\"Success\"}],\"companyInfoDetails\":[{\"company_id\":\"106\",\"company_name\":\"I2K2 Networks Pvt Ltd\",\"client_name\":\"Nikunj\"}," +
        "{\"company_id\":\"969\",\"company_name\":\"i2k2 Networks\",\"client_name\":\"Prashant\"},{\"company_id\":\"969\",\"company_name\":\"i2k2 Networks\"},{\"company_id\":\"\",\"company_name\":\"No id\"}]}";
    private const string Details =
        "{\"ResponseCode\":[{\"response_code\":1,\"response_msg\":\"Success\"}],\"companyListInfoDetails\":[{\"company_id\":\"106\",\"client_name\":\"Rahul Aggarwal\"," +
        "\"company_names\":\"I2K2 Networks Pvt Ltd\",\"email_address\":\"nikunj@example.com\",\"country_code\":\"\",\"phonenumber\":\"1204663030\"," +
        "\"company_address\":\"Sector 63 Noida\",\"city\":\"Noida\",\"state\":\"UP\",\"country\":\"India\"}]}";

    [Fact]
    public async Task CompanySearch_SendsTheTextAndCity_AndReadsEachCompanyOnce()
    {
        var (client, server, _) = Make(WithListApis());
        var login = await client.LoginAsAsync("person@example.com", "pw");
        server.Reply = () => (HttpStatusCode.OK, Found);

        var found = await client.SearchCompaniesAsync(login, "  i2k2 ");

        found.Select(c => (c.CompanyId, c.Name, c.ContactName)).ShouldBe(new[] { (106L, "I2K2 Networks Pvt Ltd", "Nikunj"), (969L, "i2k2 Networks", "Prashant") });
        server.Requests[1].url!.ToString().ShouldEndWith("/companyDetails.php");
        server.Requests[1].form.ShouldBe("{\"type\":\"json\",\"tokenid\":\"5\",\"tokenpassword\":\"Q\",\"hashkey\":\"token-1\",\"user_id\":\"374\",\"city_id\":\"\",\"company_search\":\"i2k2\"}");

        await client.SearchCompaniesAsync(login, "i2k2", "3");
        server.Requests[2].form.ShouldContain("\"city_id\":\"3\"");
    }

    [Fact]
    public async Task CompanySearch_WithNoMatch_IsEmpty_AndBlankTextNeverCallsTheServer()
    {
        var (client, server, _) = Make(WithListApis());
        var login = await client.LoginAsAsync("person@example.com", "pw");
        server.Reply = () => (HttpStatusCode.OK, "{\"ResponseCode\":[{\"response_code\":0,\"response_msg\":\"No Record Found\"}]}");

        (await client.SearchCompaniesAsync(login, "nothing like it")).ShouldBeEmpty();
        (await client.SearchCompaniesAsync(login, "   ")).ShouldBeEmpty();
        server.Requests.Count.ShouldBe(2);  // the login and one search
    }

    [Fact]
    public async Task CompanyDetails_AreRead_AndAnUnknownCompanyIsNull()
    {
        var (client, server, _) = Make(WithListApis());
        var login = await client.LoginAsAsync("person@example.com", "pw");
        server.Reply = () => (HttpStatusCode.OK, Details);

        var c = (await client.GetCompanyAsync(login, 106))!;
        c.CompanyId.ShouldBe(106);
        c.CompanyName.ShouldBe("I2K2 Networks Pvt Ltd");
        c.ContactName.ShouldBe("Rahul Aggarwal");
        c.Email.ShouldBe("nikunj@example.com");
        c.Phone.ShouldBe("1204663030");
        c.Address.ShouldBe("Sector 63 Noida");
        (c.City, c.State, c.Country).ShouldBe(("Noida", "UP", "India"));
        server.Requests[1].url!.ToString().ShouldEndWith("/getCompanyListDetails.php");
        server.Requests[1].form.ShouldEndWith("\"user_id\":\"374\",\"company_id\":\"106\"}");

        server.Reply = () => (HttpStatusCode.OK, "{\"ResponseCode\":[{\"response_code\":0,\"response_msg\":\"No Record Found\"}]}");
        (await client.GetCompanyAsync(login, 999)).ShouldBeNull();
    }
}
