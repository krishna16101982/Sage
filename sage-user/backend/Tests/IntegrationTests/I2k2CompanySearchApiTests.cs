using System.Net;
using System.Text.Json;
using SageUserApi.Tests.Infrastructure;
using Shouldly;

namespace SageUserApi.Tests.IntegrationTests;

/// <summary>
/// Signing in through i2k2, the lead page and the order form find companies in i2k2 (companyDetails.php), fill the form
/// from one company's details (getCompanyListDetails.php), and use it: the Sage company with that i2k2 company id, the
/// Sage company of the same name and city without one (linked), or a new Sage company from i2k2's details. Never added
/// to i2k2 again. A stand-in i2k2 server here, never the real one.
/// </summary>
[Collection(UserApiFixture.CollectionName)]
public class I2k2CompanySearchApiTests
{
    private readonly UserApiFixture _fx;
    public I2k2CompanySearchApiTests(UserApiFixture fx) { _fx = fx; }

    private const string Ok = "\"ResponseCode\":[{\"response_code\":1,\"response_msg\":\"Success\"}]";
    private const string NoRecord = "{\"ResponseCode\":[{\"response_code\":0,\"response_msg\":\"No Record Found\"}]}";

    private sealed record Company(long Id, string Name, string City);

    private static (HttpStatusCode, string) Reply(string page, JsonElement json, string email, Company[] companies) => page switch
    {
        "AuthenticationUserLogin.php" => (HttpStatusCode.OK, I2k2Stub.LoginSuccess(email)),
        "companyDetails.php" => companies.Where(c => c.Name.Contains(json.GetProperty("company_search").GetString()!, StringComparison.OrdinalIgnoreCase)).ToList() is { Count: > 0 } found
            ? (HttpStatusCode.OK, "{" + Ok + ",\"companyInfoDetails\":[" + string.Join(",", found.Select(c => $"{{\"company_id\":\"{c.Id}\",\"company_name\":\"{c.Name}\",\"client_name\":\"Contact {c.Id}\"}}")) + "]}")
            : (HttpStatusCode.OK, NoRecord),
        "getCompanyListDetails.php" => companies.FirstOrDefault(c => c.Id.ToString() == json.GetProperty("company_id").GetString()) is { } one
            ? (HttpStatusCode.OK, "{" + Ok + $",\"companyListInfoDetails\":[{{\"company_id\":\"{one.Id}\",\"client_name\":\"Rahul Aggarwal\",\"company_names\":\"{one.Name}\"," +
                $"\"email_address\":\"rahul@example.com\",\"country_code\":\"\",\"phonenumber\":\"09528619654\",\"company_address\":\"Sector 63\"," +
                $"\"city\":\"{one.City}\",\"state\":\"UP\",\"country\":\"India\"}}]}}")
            : (HttpStatusCode.OK, NoRecord),
        _ => (HttpStatusCode.NotFound, "<html>Not Found</html>")
    };

    [Fact]
    public async Task SearchDetailsAndUse_FindTheCompanyInI2k2_AndSageKeepsOneCompanyPerI2k2Company()
    {
        var stub = new I2k2Stub();
        await using var factory = I2k2Stub.Factory(_fx, stub);
        var c = I2k2Stub.Client(factory);
        var user = await SalesData.CreateAsync(_fx.Db, "SalesPerson");
        string email = $"{user.Username}@sales.example.com";
        string tag = Guid.NewGuid().ToString("N")[..8];
        long id1 = Random.Shared.NextInt64(1_000_000, 4_000_000_000), id2 = id1 + 1, id3 = id1 + 2;
        var companies = new[]
        {
            new Company(id1, $"Juniper {tag} Pvt Ltd", "Noida"), new Company(id2, $"Juniper {tag} Labs", "Pune"), new Company(id3, $"Cedar {tag}", "Agra")
        };
        stub.Reply = (page, json) => Reply(page, json, email, companies);
        string token = (await UserHttp.LoginAsync(c, email, "i2k2-password")).AccessToken!;
        Task<ApiResult> Call(HttpMethod m, string url) => UserHttp.SendAsync(c, m, url, null, token);

        // Search: i2k2's companies, not Sage's list; with the person's own i2k2 login.
        var found = await Call(HttpMethod.Get, $"/api/user/customers/i2k2?search={Uri.EscapeDataString("Juniper " + tag)}");
        found.Status.ShouldBe(200, found.Root.ToString());
        found.Data.EnumerateArray().Select(x => x.GetProperty("i2k2CompanyId").GetInt64()).ShouldBe(new[] { id1, id2 });
        found.Data[0].GetProperty("name").GetString().ShouldBe(companies[0].Name);
        found.Data[0].GetProperty("contactName").GetString().ShouldBe($"Contact {id1}");
        found.Data[0].GetProperty("sageId").ValueKind.ShouldBe(JsonValueKind.Null);
        var sent = stub.Requests.Last(r => r.page == "companyDetails.php").json;
        sent.GetProperty("company_search").GetString().ShouldBe("Juniper " + tag);
        sent.GetProperty("hashkey").GetString().ShouldBe("i2k2-secret-token");
        sent.GetProperty("tokenid").GetString().ShouldBe("id-CompanySearch");
        (await Call(HttpMethod.Get, "/api/user/customers/i2k2?search=nothing-like-it")).Data.GetArrayLength().ShouldBe(0);
        (await Call(HttpMethod.Get, "/api/user/customers/i2k2?search=ab")).Data.GetArrayLength().ShouldBe(0);   // under 3 letters: i2k2 not asked
        stub.Requests.Count(r => r.page == "companyDetails.php").ShouldBe(2);

        // Details: to fill the form (the phone as Sage keeps it).
        var details = await Call(HttpMethod.Get, $"/api/user/customers/i2k2/{id1}");
        details.Status.ShouldBe(200, details.Root.ToString());
        details.Data.GetProperty("companyName").GetString().ShouldBe(companies[0].Name);
        details.Data.GetProperty("contactName").GetString().ShouldBe("Rahul Aggarwal");
        details.Data.GetProperty("email").GetString().ShouldBe("rahul@example.com");
        details.Data.GetProperty("phone").GetString().ShouldBe("9528619654");
        (details.Data.GetProperty("city").GetString(), details.Data.GetProperty("state").GetString()).ShouldBe(("Noida", "UP"));
        stub.Requests.Last(r => r.page == "getCompanyListDetails.php").json.GetProperty("company_id").GetString().ShouldBe(id1.ToString());
        (await Call(HttpMethod.Get, "/api/user/customers/i2k2/12345")).Status.ShouldBe(404);

        // Use: added to Sage from i2k2's details with its i2k2 company id, never added to i2k2 again; used again = the same company.
        var used = await Call(HttpMethod.Post, $"/api/user/customers/i2k2/{id1}");
        used.Status.ShouldBe(201, used.Root.ToString());
        var sageId = used.Data.GetProperty("id").GetGuid();
        used.Data.GetProperty("name").GetString().ShouldBe(companies[0].Name);
        used.Data.GetProperty("i2k2CompanyId").GetInt64().ShouldBe(id1);
        used.Data.GetProperty("contactPerson").GetString().ShouldBe("Rahul Aggarwal");
        stub.Requests.ShouldNotContain(r => r.page == "addCompanyDetails.php");
        var again = await Call(HttpMethod.Post, $"/api/user/customers/i2k2/{id1}");
        again.Status.ShouldBe(200);
        again.Data.GetProperty("id").GetGuid().ShouldBe(sageId);
        (await Call(HttpMethod.Get, $"/api/user/customers/i2k2?search={Uri.EscapeDataString("Juniper " + tag)}")).Data[0].GetProperty("sageId").GetGuid().ShouldBe(sageId);

        // Saving a lead sends the form's details: saved on the same Sage company, the old ones kept in its history.
        Task<int> History() => _fx.Db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.CustomerDetailHistory h JOIN dbo.Customers c ON c.Id = h.CustomerId WHERE c.PublicId = @p", new[] { TestDb.P("@p", sageId) });
        var saved = await UserHttp.SendAsync(c, HttpMethod.Post, $"/api/user/customers/i2k2/{id1}",
            new { name = companies[0].Name, contactPerson = "Meera Iyer", email = "meera@example.com", phone = "9876543210", address = "", city = "Noida" }, token);
        saved.Status.ShouldBe(200, saved.Root.ToString());
        saved.Data.GetProperty("id").GetGuid().ShouldBe(sageId);
        saved.Data.GetProperty("contactPerson").GetString().ShouldBe("Meera Iyer");
        saved.Data.GetProperty("email").GetString().ShouldBe("meera@example.com");
        saved.Data.GetProperty("address").GetString().ShouldBe("Sector 63");   // empty = kept
        (await History()).ShouldBe(1);
        (await _fx.Db.ExecuteScalarAsync<string>(
            "SELECT TOP 1 h.ContactPerson FROM dbo.CustomerDetailHistory h JOIN dbo.Customers c ON c.Id = h.CustomerId WHERE c.PublicId = @p ORDER BY h.Id DESC",
            new[] { TestDb.P("@p", sageId) })).ShouldBe("Rahul Aggarwal");   // what it was before
        // The same details again: nothing changed, no history row; and still one Sage company for this i2k2 company.
        (await UserHttp.SendAsync(c, HttpMethod.Post, $"/api/user/customers/i2k2/{id1}", new { contactPerson = "Meera Iyer", email = "meera@example.com" }, token)).Status.ShouldBe(200);
        (await History()).ShouldBe(1);
        (await _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Customers WHERE I2k2CompanyId = @i", new[] { TestDb.P("@i", id1) })).ShouldBe(1);
        (await UserHttp.SendAsync(c, HttpMethod.Post, $"/api/user/customers/i2k2/{id1}", new { email = "not-an-email" }, token)).Status.ShouldBe(400);

        // Next on the lead page now fills from what is saved in Sage, not from i2k2.
        int detailsCalls = stub.Requests.Count(r => r.page == "getCompanyListDetails.php");
        var fromSage = await Call(HttpMethod.Get, $"/api/user/customers/i2k2/{id1}");
        fromSage.Data.GetProperty("fromSage").GetBoolean().ShouldBeTrue();
        fromSage.Data.GetProperty("contactName").GetString().ShouldBe("Meera Iyer");
        stub.Requests.Count(r => r.page == "getCompanyListDetails.php").ShouldBe(detailsCalls);

        // A Sage company of the same name and city added before (no i2k2 id) is linked, not added twice.
        var before = await _fx.Db.ExecuteScalarAsync<Guid>(
            "INSERT dbo.Customers (PublicId, Name, City) OUTPUT INSERTED.PublicId VALUES (NEWID(), @n, N'Agra')", new[] { TestDb.P("@n", companies[2].Name) });
        var linked = await Call(HttpMethod.Post, $"/api/user/customers/i2k2/{id3}");
        linked.Status.ShouldBe(200, linked.Root.ToString());
        linked.Data.GetProperty("id").GetGuid().ShouldBe(before);
        (await _fx.Db.ExecuteScalarAsync<long>("SELECT I2k2CompanyId FROM dbo.Customers WHERE PublicId = @p", new[] { TestDb.P("@p", before) })).ShouldBe(id3);
        (await _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Customers WHERE Name = @n", new[] { TestDb.P("@n", companies[2].Name) })).ShouldBe(1);
    }

    [Fact]
    public async Task WithDatabaseSignIn_TheI2k2SearchIsOff()
    {
        var token = (await UserHttp.LoginAsync(_fx.CreateClient(), (await SalesData.CreateAsync(_fx.Db)).Username, SalesData.Password)).AccessToken!;
        (await UserHttp.SendAsync(_fx.CreateClient(), HttpMethod.Get, "/api/user/customers/i2k2?search=acme", null, token)).Status.ShouldBe(400);
        (await UserHttp.SendAsync(_fx.CreateClient(), HttpMethod.Post, "/api/user/customers/i2k2/5", null, token)).Status.ShouldBe(400);
    }
}
