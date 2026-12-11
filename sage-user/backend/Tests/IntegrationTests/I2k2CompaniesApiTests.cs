using System.Net;
using System.Text.Json;
using SageUserApi.Tests.Infrastructure;
using Shouldly;

namespace SageUserApi.Tests.IntegrationTests;

/// <summary>
/// Signing in through i2k2: the Add company page's lists come from i2k2, and a new company is created in i2k2 first,
/// then in Sage with i2k2's company id (a stand-in i2k2 server here, never the real one).
/// </summary>
[Collection(UserApiFixture.CollectionName)]
public class I2k2CompaniesApiTests
{
    private readonly UserApiFixture _fx;
    public I2k2CompaniesApiTests(UserApiFixture fx) { _fx = fx; }

    private const string Ok = "\"ResponseCode\":[{\"response_code\":1,\"response_msg\":\"Success\"}]";

    private static (HttpStatusCode, string) Lists(string page, JsonElement json, string email, long newCompanyId) => page switch
    {
        "AuthenticationUserLogin.php" => (HttpStatusCode.OK, I2k2Stub.LoginSuccess(email)),
        "stateDetails.php" => (HttpStatusCode.OK, "{" + Ok + ",\"stateInfoDetails\":[{\"state_id\":\"9\",\"state_name\":\"UTTAR PRADESH\"},{\"state_id\":\"7\",\"state_name\":\"DELHI\"}]}"),
        "cityDetails.php" => (HttpStatusCode.OK, json.GetProperty("state_id").GetString() == "9"
            ? "{" + Ok + ",\"cityInfoDetails\":[{\"city_id\":\"3\",\"city_name\":\"Noida \"},{\"city_id\":\"4\",\"city_name\":\"Agra\"}]}"
            : "{" + Ok + ",\"cityInfoDetails\":[{\"city_id\":\"70\",\"city_name\":\"New Delhi\"}]}"),
        // The industry answer calls its list "cityInfoDetails" and its id "city_id" (as in the document): read anyway.
        "getIndustry.php" => (HttpStatusCode.OK, "{" + Ok + ",\"cityInfoDetails\":[{\"city_id\":\"23\",\"industry_name\":\"Technology i2k2\"}]}"),
        "getBusinessType.php" => (HttpStatusCode.OK, "{" + Ok + ",\"businessTypeDetails\":[{\"business_type_id\":\"2\",\"business_type_name\":\"Private Limited i2k2\"}]}"),
        "getcusomettype.php" => (HttpStatusCode.OK, "{" + Ok + ",\"customerTypeDetails\":[{\"customer_type_id\":\"5\",\"customer_type_name\":\"Enterprise i2k2\"}]}"),
        "addCompanyDetails.php" => (HttpStatusCode.OK, $"{{\"ResponseCode\":[{{\"response_code\":1,\"response_msg\":\"Company Created Successfully\",\"last_insert_companyid\":{newCompanyId}}}]}}"),
        _ => (HttpStatusCode.NotFound, "<html>Not Found</html>")
    };

    [Fact]
    public async Task AddCompany_GoesToI2k2First_ThenSageKeepsTheI2k2CompanyId()
    {
        var stub = new I2k2Stub();
        await using var factory = I2k2Stub.Factory(_fx, stub);
        var c = I2k2Stub.Client(factory);

        var user = await SalesData.CreateAsync(_fx.Db, "SalesPerson");
        string email = $"{user.Username}@sales.example.com";
        long i2k2Id = Random.Shared.NextInt64(1_000_000, 9_000_000_000);
        stub.Reply = (page, json) => Lists(page, json, email, i2k2Id);

        var login = await UserHttp.LoginAsync(c, email, "i2k2-password");
        login.Status.ShouldBe(200, login.Root.ToString());
        string token = login.AccessToken!;

        // The lists, asked with the person's own i2k2 login (hashkey + user_id) and each API's own tokens.
        var lists = await UserHttp.SendAsync(c, HttpMethod.Get, "/api/user/company-api/lists", null, token);
        lists.Status.ShouldBe(200, lists.Root.ToString());
        lists.Data.GetProperty("states").GetArrayLength().ShouldBe(2);
        lists.Data.GetProperty("industries")[0].GetProperty("id").GetString().ShouldBe("23");
        lists.Data.GetProperty("industries")[0].GetProperty("name").GetString().ShouldBe("Technology i2k2");
        lists.Data.GetProperty("businessTypes")[0].GetProperty("name").GetString().ShouldBe("Private Limited i2k2");
        lists.Data.GetProperty("customerTypes")[0].GetProperty("id").GetString().ShouldBe("5");
        lists.Data.GetProperty("warnings").GetArrayLength().ShouldBe(0);
        lists.Root.ToString().ShouldNotContain("i2k2-secret-token");
        var states = stub.Requests.Last(r => r.page == "stateDetails.php").json;
        states.GetProperty("hashkey").GetString().ShouldBe("i2k2-secret-token");
        states.GetProperty("user_id").GetString().ShouldBe("374");
        states.GetProperty("tokenid").GetString().ShouldBe("id-States");

        var cities = await UserHttp.SendAsync(c, HttpMethod.Get, "/api/user/company-api/cities?stateId=9", null, token);
        cities.Status.ShouldBe(200);
        cities.Data[0].GetProperty("name").GetString().ShouldBe("Noida");
        stub.Requests.Last(r => r.page == "cityDetails.php").json.GetProperty("state_id").GetString().ShouldBe("9");
        stub.Requests.Last(r => r.page == "cityDetails.php").json.TryGetProperty("state", out _).ShouldBeFalse();

        string name = "I2k2 Co " + Guid.NewGuid().ToString("N")[..8];
        object Body(string cityId) => new
        {
            name, contactPerson = "Asha Rao", email = "asha@example.com", phone = "9876543210", address = "A-61, Sector 63",
            i2k2StateId = "9", i2k2CityId = cityId, i2k2IndustryId = "23", i2k2BusinessTypeId = "2", i2k2CustomerTypeId = "5",
            industryId = 999999 // ignored: the industry comes from i2k2
        };

        // A city of another state: refused before i2k2 is asked to add anything.
        var wrongCity = await UserHttp.SendAsync(c, HttpMethod.Post, "/api/user/customers", Body("70"), token);
        wrongCity.Status.ShouldBe(400);
        wrongCity.Root.ToString().ShouldContain("Choose the city from the i2k2 list");
        stub.Requests.Any(r => r.page == "addCompanyDetails.php").ShouldBeFalse();

        // Added: in i2k2 first, then in Sage with i2k2's company id and i2k2's names.
        var created = await UserHttp.SendAsync(c, HttpMethod.Post, "/api/user/customers", Body("3"), token);
        created.Status.ShouldBe(201, created.Root.ToString());
        created.Data.GetProperty("i2k2CompanyId").GetInt64().ShouldBe(i2k2Id);
        created.Data.GetProperty("city").GetString().ShouldBe("Noida");
        created.Data.GetProperty("state").GetString().ShouldBe("UTTAR PRADESH");
        created.Data.GetProperty("industryName").GetString().ShouldBe("Technology i2k2");
        created.Data.GetProperty("businessTypeName").GetString().ShouldBe("Private Limited i2k2");
        created.Data.GetProperty("customerTypeName").GetString().ShouldBe("Enterprise i2k2");
        var add = stub.Requests.Single(r => r.page == "addCompanyDetails.php").json;
        add.GetProperty("company_names").GetString().ShouldBe(name);
        add.GetProperty("client_name").GetString().ShouldBe("Asha Rao");
        add.GetProperty("email_address").GetString().ShouldBe("asha@example.com");
        add.GetProperty("phonenumber").GetString().ShouldBe("9876543210");
        add.GetProperty("city").GetString().ShouldBe("Noida");
        add.GetProperty("city_id").GetString().ShouldBe("3");
        add.GetProperty("state_id").GetString().ShouldBe("9");
        add.GetProperty("industry_name").GetString().ShouldBe("Technology i2k2");
        add.GetProperty("customer_type").GetString().ShouldBe("Enterprise i2k2");
        add.GetProperty("business_type").GetString().ShouldBe("Private Limited i2k2");
        add.EnumerateObject().Select(p => p.Name).ShouldBe(new[]
        {
            "type", "tokenid", "tokenpassword", "hashkey", "user_id", "company_id", "client_name", "company_names", "email_address", "phonenumber",
            "company_address", "city", "city_id", "state", "state_id", "country", "industry_name", "customer_type", "business_type"
        });
        add.GetProperty("company_id").ValueKind.ShouldBe(JsonValueKind.Number); // "company_id": 0, a number
        add.GetProperty("company_id").GetInt32().ShouldBe(0);
        add.GetProperty("hashkey").GetString().ShouldBe("i2k2-secret-token");
        add.GetProperty("tokenid").GetString().ShouldBe("id-CompanyCreate");
        (await _fx.Db.ExecuteScalarAsync<long>("SELECT I2k2CompanyId FROM dbo.Customers WHERE Name = @n", new[] { TestDb.P("@n", name) })).ShouldBe(i2k2Id);

        // The same company again: Sage refuses it before i2k2 is asked (no second i2k2 company).
        var again = await UserHttp.SendAsync(c, HttpMethod.Post, "/api/user/customers", Body("3"), token);
        again.Status.ShouldBe(409);
        stub.Requests.Count(r => r.page == "addCompanyDetails.php").ShouldBe(1);

        // i2k2 refuses: its message, nothing saved in Sage.
        stub.Reply = (page, json) => page == "addCompanyDetails.php"
            ? (HttpStatusCode.OK, "{\"ResponseCode\":[{\"response_code\":0,\"response_msg\":\"Company already exists\"}]}")
            : Lists(page, json, email, i2k2Id);
        string other = "I2k2 Co " + Guid.NewGuid().ToString("N")[..8];
        var refused = await UserHttp.SendAsync(c, HttpMethod.Post, "/api/user/customers",
            new { name = other, contactPerson = "B", email = "b@example.com", phone = "9876543211", i2k2StateId = "9", i2k2CityId = "4", i2k2IndustryId = "23" }, token);
        refused.Status.ShouldBe(400);
        refused.Root.ToString().ShouldContain("Company already exists");
        (await _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Customers WHERE Name = @n", new[] { TestDb.P("@n", other) })).ShouldBe(0);
    }

    [Fact]
    public async Task WithoutAnI2k2Login_ThePersonIsToldToSignInAgain()
    {
        var stub = new I2k2Stub();
        await using var factory = I2k2Stub.Factory(_fx, stub);

        // Signed in to Sage (same token keys) but this API holds no i2k2 login for them, e.g. after a restart.
        var user = await SalesData.CreateAsync(_fx.Db, "SalesPerson");
        string token = (await UserHttp.LoginAsync(_fx.CreateClient(), user.Username, user.Password)).AccessToken!;

        var lists = await UserHttp.SendAsync(I2k2Stub.Client(factory), HttpMethod.Get, "/api/user/company-api/lists", null, token);
        lists.Status.ShouldBe(400);
        lists.FirstMessage.ShouldContain("sign in again");
        stub.Requests.ShouldBeEmpty();
    }
}
