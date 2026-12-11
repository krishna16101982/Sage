using System.Text.Json;
using SageAdminApi.Tests.Infrastructure;
using Shouldly;

namespace SageAdminApi.Tests.IntegrationTests.Products;

/// <summary>Module / Solutions of a product and the order form logos of products and modules (DDL 037).</summary>
[Collection(ApiFixture.CollectionName)]
public class ProductModulesApiTests
{
    private readonly ApiFixture _fx;
    public ProductModulesApiTests(ApiFixture fx) { _fx = fx; }

    private const string Base = "/api/admin/products";
    private static string Uniq(string prefix) => prefix + Guid.NewGuid().ToString("N")[..8];

    private async Task<string> TokenAsync(params string[] permissions)
    {
        var u = await TestData.CreateUserAsync(_fx.Db);
        if (permissions.Length > 0) await TestData.AssignGroupAsync(_fx.Db, u, permissions);
        return (await AuthHttp.LoginAsync(_fx.CreateClient(), u.Username, u.Password)).AccessToken!;
    }

    private Task<ApiResult> Call(HttpMethod m, string url, string? token, object? body = null)
        => AuthHttp.SendAsync(_fx.CreateClient(), m, url, body, token);

    private async Task<long> ProductAsync(string token)
    {
        var cat = await Call(HttpMethod.Post, $"{Base}/categories", token, new { code = Uniq("C"), name = Uniq("Category "), sortOrder = 900 });
        cat.Status.ShouldBe(201, cat.Root.ToString());
        var prod = await Call(HttpMethod.Post, Base, token, new { categoryId = cat.Data.GetProperty("id").GetInt64(), code = Uniq("P"), name = Uniq("Freshworks "), sortOrder = 1 });
        prod.Status.ShouldBe(201, prod.Root.ToString());
        return prod.Data.GetProperty("id").GetInt64();
    }

    private async Task<JsonElement> ProductInCatalogAsync(string token, long productId)
    {
        var catalog = await Call(HttpMethod.Get, $"{Base}/catalog?includeInactive=true", token);
        catalog.Status.ShouldBe(200);
        return catalog.Data.EnumerateArray().SelectMany(c => c.GetProperty("products").EnumerateArray()).Single(p => p.GetProperty("id").GetInt64() == productId);
    }

    /// <summary>A real PNG of the given size (1 x 1 pixel data repeated is not needed: only the header is checked).</summary>
    private static byte[] Png(int width, int height, int extraBytes = 0)
    {
        var bytes = new List<byte> { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R' };
        bytes.AddRange(BitConverter.GetBytes(width).Reverse());
        bytes.AddRange(BitConverter.GetBytes(height).Reverse());
        bytes.AddRange(new byte[] { 8, 6, 0, 0, 0, 0, 0, 0, 0 });
        bytes.AddRange(new byte[extraBytes]);
        return bytes.ToArray();
    }

    [Fact]
    public async Task Modules_AreAdded_Renamed_TurnedOff_AndShownInTheCatalog()
    {
        var admin = await TokenAsync("Product.View", "Product.Add", "Product.Edit");
        long product = await ProductAsync(admin);

        // Product.View only: no changes.
        (await Call(HttpMethod.Post, $"{Base}/{product}/modules", await TokenAsync("Product.View"), new { name = "IT Service" })).Status.ShouldBe(403);

        var it = await Call(HttpMethod.Post, $"{Base}/{product}/modules", admin, new { name = "IT Service", sortOrder = 10 });
        it.Status.ShouldBe(201, it.Root.ToString());
        long itId = it.Data.GetProperty("id").GetInt64();
        it.Data.GetProperty("isActive").GetBoolean().ShouldBeTrue();
        (await Call(HttpMethod.Post, $"{Base}/{product}/modules", admin, new { name = "CRM", sortOrder = 5 })).Status.ShouldBe(201);
        (await Call(HttpMethod.Post, $"{Base}/{product}/modules", admin, new { name = "IT Service" })).Status.ShouldBe(409);
        (await Call(HttpMethod.Post, $"{Base}/{product}/modules", admin, new { name = " " })).Status.ShouldBe(400);
        (await Call(HttpMethod.Post, $"{Base}/999999999/modules", admin, new { name = "X" })).Status.ShouldBe(404);

        // Catalog: modules in their order, under the product.
        var p = await ProductInCatalogAsync(admin, product);
        p.GetProperty("modules").EnumerateArray().Select(m => m.GetProperty("name").GetString()).ShouldBe(new[] { "CRM", "IT Service" });
        p.GetProperty("hasLogo").GetBoolean().ShouldBeFalse();

        var renamed = await Call(HttpMethod.Put, $"{Base}/{product}/modules/{itId}", admin, new { name = "IT Service Management", sortOrder = 1, isActive = false });
        renamed.Status.ShouldBe(200, renamed.Root.ToString());
        renamed.Data.GetProperty("name").GetString().ShouldBe("IT Service Management");
        renamed.Data.GetProperty("isActive").GetBoolean().ShouldBeFalse();
        // Turned off: still listed for management, not in the catalog of what can be sold.
        (await Call(HttpMethod.Get, $"{Base}/catalog?includeInactive=false", admin)).Data.EnumerateArray()
            .SelectMany(c => c.GetProperty("products").EnumerateArray()).Where(x => x.GetProperty("id").GetInt64() == product)
            .SelectMany(x => x.GetProperty("modules").EnumerateArray()).Select(m => m.GetProperty("name").GetString()).ShouldNotContain("IT Service Management");
        (await Call(HttpMethod.Put, $"{Base}/{product}/modules/999999999", admin, new { name = "X", isActive = true })).Status.ShouldBe(404);

        (await _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.AuditLogs WHERE EntityType = 'ProductModule' AND EntityId = @e",
            new[] { TestDb.P("@e", itId.ToString()) })).ShouldBe(2);
    }

    [Fact]
    public async Task Plans_CanHaveABasePlusExtraPrice()
    {
        var admin = await TokenAsync("Product.View", "Product.Add", "Product.Edit");
        long product = await ProductAsync(admin);
        object Plan(string name, object? includedUnits, object? extraUnitPrice, decimal price = 4495m) => new
        {
            name, durationUnit = "Month", durationCount = 1, price, cost = 3000m, sortOrder = 1, includedUnits, extraUnitPrice, extraUnitCost = 40m
        };

        var created = await Call(HttpMethod.Post, $"{Base}/{product}/plans", admin, Plan("Growth", 50, 85m));
        created.Status.ShouldBe(201, created.Root.ToString());
        created.Data.GetProperty("includedUnits").GetInt32().ShouldBe(50);
        created.Data.GetProperty("extraUnitPrice").GetDecimal().ShouldBe(85m);
        created.Data.GetProperty("extraUnitCost").GetDecimal().ShouldBe(40m);

        (await Call(HttpMethod.Post, $"{Base}/{product}/plans", admin, Plan("No extra price", 50, null))).Status.ShouldBe(400);
        (await Call(HttpMethod.Post, $"{Base}/{product}/plans", admin, Plan("Zero base", 50, 85m, price: 0m))).Status.ShouldBe(400);
        (await Call(HttpMethod.Post, $"{Base}/{product}/plans", admin, Plan("No units", 0, 85m))).Status.ShouldBe(400);

        // Back to a normal per-unit price: the extra fields are cleared.
        long id = created.Data.GetProperty("id").GetInt64();
        var normal = await Call(HttpMethod.Put, $"{Base}/plans/{id}", admin, new { name = "Growth", durationUnit = "Month", durationCount = 1, price = 100m, cost = 50m, sortOrder = 1, isActive = true });
        normal.Status.ShouldBe(200, normal.Root.ToString());
        normal.Data.GetProperty("includedUnits").ValueKind.ShouldBe(JsonValueKind.Null);
        normal.Data.GetProperty("extraUnitPrice").ValueKind.ShouldBe(JsonValueKind.Null);
        normal.Data.GetProperty("priceType").GetString().ShouldBe("Fixed");
        created.Data.GetProperty("priceType").GetString().ShouldBe("BasePlusExtra");

        // The price type chosen in the form: no fixed price stores price 0; a fixed price must be above 0; unknown types are refused.
        var open = await Call(HttpMethod.Post, $"{Base}/{product}/plans", admin, new { name = "Custom", durationUnit = "Month", durationCount = 1, price = 999m, cost = 0m, sortOrder = 2, priceType = "Open" });
        open.Status.ShouldBe(201, open.Root.ToString());
        open.Data.GetProperty("priceType").GetString().ShouldBe("Open");
        open.Data.GetProperty("price").GetDecimal().ShouldBe(0m);
        (await Call(HttpMethod.Post, $"{Base}/{product}/plans", admin, new { name = "Free", durationUnit = "Month", durationCount = 1, price = 0m, cost = 0m, sortOrder = 3, priceType = "Fixed" })).Status.ShouldBe(400);
        (await Call(HttpMethod.Post, $"{Base}/{product}/plans", admin, new { name = "Odd", durationUnit = "Month", durationCount = 1, price = 10m, cost = 0m, sortOrder = 4, priceType = "Weekly" })).Status.ShouldBe(400);
        // Saving seat ranges makes it a seat-range plan.
        long openId = open.Data.GetProperty("id").GetInt64();
        int fy = DateTime.UtcNow.AddMinutes(330).Month >= 4 ? DateTime.UtcNow.AddMinutes(330).Year + 1 : DateTime.UtcNow.AddMinutes(330).Year;
        (await Call(HttpMethod.Put, $"{Base}/plans/{openId}/seat-prices/{fy}", admin, new { ranges = new[] { new { minSeats = 1, maxSeats = (int?)null, price = 100m, cost = (decimal?)null } } })).Status.ShouldBe(200);
        (await _fx.Db.ExecuteScalarAsync<string>("SELECT PriceType FROM dbo.ProductPlans WHERE Id = @id", new[] { TestDb.P("@id", openId) })).ShouldBe("SeatRanges");
    }

    [Fact]
    public async Task Products_HaveAUnitName_DefaultSeat()
    {
        var admin = await TokenAsync("Product.View", "Product.Add", "Product.Edit");
        var cat = await Call(HttpMethod.Post, $"{Base}/categories", admin, new { code = Uniq("C"), name = Uniq("Category "), sortOrder = 900 });
        long categoryId = cat.Data.GetProperty("id").GetInt64();
        var created = await Call(HttpMethod.Post, Base, admin, new { categoryId, code = Uniq("P"), name = Uniq("greytHR "), sortOrder = 1, unitName = " Employee <b> " });
        created.Status.ShouldBe(201, created.Root.ToString());
        created.Data.GetProperty("unitName").GetString().ShouldBe("Employee");
        long id = created.Data.GetProperty("id").GetInt64();
        var cleared = await Call(HttpMethod.Put, $"{Base}/{id}", admin, new { categoryId, name = created.Data.GetProperty("name").GetString(), sortOrder = 1, isActive = true, unitName = "" });
        cleared.Status.ShouldBe(200, cleared.Root.ToString());
        cleared.Data.GetProperty("unitName").ValueKind.ShouldBe(JsonValueKind.Null);   // empty = Seat
    }

    [Fact]
    public async Task ProductWording_OverridesTheGeneralTextSectionBySection()
    {
        var admin = await TokenAsync("Product.View", "Product.Add", "Product.Edit");
        long product = await ProductAsync(admin);

        var get = await Call(HttpMethod.Get, $"{Base}/{product}/wording", admin);
        get.Status.ShouldBe(200, get.Root.ToString());
        var keys = get.Data.EnumerateArray().Select(s => s.GetProperty("key").GetString()).ToList();
        keys.ShouldBe(new[] { "signReturnLine", "signReturnInstruction", "orderNotes", "freeMonthNote", "taxInformation", "signatureClauses", "footer" });
        get.Data.EnumerateArray().All(s => s.GetProperty("value").ValueKind == JsonValueKind.Null).ShouldBeTrue();
        get.Data.EnumerateArray().Single(s => s.GetProperty("key").GetString() == "footer").GetProperty("standard").GetString().ShouldNotBeNullOrEmpty();

        (await Call(HttpMethod.Put, $"{Base}/{product}/wording", await TokenAsync("Product.View"), new { values = new { footer = "x" } })).Status.ShouldBe(403);

        var saved = await Call(HttpMethod.Put, $"{Base}/{product}/wording", admin, new
        {
            values = new { signatureClauses = "greytHR clause one.\r\n<b>greytHR</b> clause two.", footer = "  ", taxInformation = "GST {gstPercent}% applies." }
        });
        saved.Status.ShouldBe(200, saved.Root.ToString());
        string? Value(ApiResult r, string key) => r.Data.EnumerateArray().Single(s => s.GetProperty("key").GetString() == key).GetProperty("value").GetString();
        Value(saved, "signatureClauses").ShouldBe("greytHR clause one.\ngreytHR clause two.");   // tags removed, lines kept
        Value(saved, "taxInformation").ShouldBe("GST {gstPercent}% applies.");
        Value(saved, "footer").ShouldBeNull();                                                    // empty = general text
        (await _fx.Db.ExecuteScalarAsync<string>("SELECT OrderWording FROM dbo.Products WHERE Id = @id", new[] { TestDb.P("@id", product) }))!
            .ShouldNotContain("footer");

        (await Call(HttpMethod.Put, $"{Base}/{product}/wording", admin, new { values = new { orderNotes = new string('x', 4001) } })).Status.ShouldBe(400);
        // Everything empty: back to the general text for every section.
        (await Call(HttpMethod.Put, $"{Base}/{product}/wording", admin, new { values = new { } })).Status.ShouldBe(200);
        (await _fx.Db.ExecuteScalarAsync<object>("SELECT OrderWording FROM dbo.Products WHERE Id = @id", new[] { TestDb.P("@id", product) })).ShouldBeNull();
        (await Call(HttpMethod.Get, $"{Base}/999999999/wording", admin)).Status.ShouldBe(404);
    }

    [Fact]
    public async Task Logos_ArePngUpTo1Mb_ForProductsAndModules()
    {
        var admin = await TokenAsync("Product.View", "Product.Add", "Product.Edit");
        long product = await ProductAsync(admin);
        string png = Convert.ToBase64String(Png(600, 150));

        (await Call(HttpMethod.Get, $"{Base}/{product}/logo", admin)).Status.ShouldBe(404);   // none yet
        (await Call(HttpMethod.Put, $"{Base}/{product}/logo", await TokenAsync("Product.View"), new { data = png })).Status.ShouldBe(403);

        var saved = await Call(HttpMethod.Put, $"{Base}/{product}/logo", admin, new { data = "data:image/png;base64," + png });
        saved.Status.ShouldBe(200, saved.Root.ToString());
        saved.Data.GetProperty("path").GetString().ShouldBe($"product-{product}.png");
        (await Call(HttpMethod.Get, $"{Base}/{product}/logo", admin)).Data.GetProperty("data").GetString().ShouldBe(png);
        var p = await ProductInCatalogAsync(admin, product);
        p.GetProperty("hasLogo").GetBoolean().ShouldBeTrue();
        p.GetProperty("logoPath").GetString().ShouldBe($"product-{product}.png");
        p.GetProperty("logoVersion").GetString().ShouldNotBeNullOrEmpty();

        // The PNG is a file in the logo folder (DDL 044); the database keeps its path, not the picture.
        string productFile = Path.Combine(ApiFixture.LogosPath, $"product-{product}.png");
        File.ReadAllBytes(productFile).ShouldBe(Convert.FromBase64String(png));
        (await _fx.Db.ExecuteScalarAsync<string>("SELECT LogoPath FROM dbo.Products WHERE Id = @id", new[] { TestDb.P("@id", product) })).ShouldBe($"product-{product}.png");
        (await _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Products WHERE Id = @id AND Logo IS NULL", new[] { TestDb.P("@id", product) })).ShouldBe(1);

        // A logo uploaded before DDL 044 (kept in the database) is still read, and uploading again moves it to a file.
        await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.Products SET LogoPath = NULL, Logo = @l WHERE Id = @id",
            new[] { new Microsoft.Data.SqlClient.SqlParameter("@l", System.Data.SqlDbType.VarBinary, -1) { Value = Png(64, 32) }, TestDb.P("@id", product) });
        (await Call(HttpMethod.Get, $"{Base}/{product}/logo", admin)).Data.GetProperty("data").GetString().ShouldBe(Convert.ToBase64String(Png(64, 32)));
        (await Call(HttpMethod.Put, $"{Base}/{product}/logo", admin, new { data = png })).Status.ShouldBe(200);
        (await _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Products WHERE Id = @id AND Logo IS NULL AND LogoPath IS NOT NULL", new[] { TestDb.P("@id", product) })).ShouldBe(1);

        // Wrong files are refused.
        (await Call(HttpMethod.Put, $"{Base}/{product}/logo", admin, new { data = Convert.ToBase64String(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20 }) })).Status.ShouldBe(400); // JPEG
        (await Call(HttpMethod.Put, $"{Base}/{product}/logo", admin, new { data = "not base64!" })).Status.ShouldBe(400);
        (await Call(HttpMethod.Put, $"{Base}/{product}/logo", admin, new { data = Convert.ToBase64String(Png(600, 150, 1024 * 1024)) })).Status.ShouldBe(400); // > 1 MB
        (await Call(HttpMethod.Put, $"{Base}/{product}/logo", admin, new { data = Convert.ToBase64String(Png(4, 4)) })).Status.ShouldBe(400);              // too small

        // A module's own logo.
        long module = (await Call(HttpMethod.Post, $"{Base}/{product}/modules", admin, new { name = "Zoho CRM" })).Data.GetProperty("id").GetInt64();
        (await Call(HttpMethod.Put, $"{Base}/modules/{module}/logo", admin, new { data = png })).Status.ShouldBe(200);
        string moduleFile = Path.Combine(ApiFixture.LogosPath, $"module-{module}.png");
        File.Exists(moduleFile).ShouldBeTrue();
        (await ProductInCatalogAsync(admin, product)).GetProperty("modules")[0].GetProperty("hasLogo").GetBoolean().ShouldBeTrue();

        // Removing.
        (await Call(HttpMethod.Delete, $"{Base}/modules/{module}/logo", admin)).Status.ShouldBe(200);
        (await Call(HttpMethod.Delete, $"{Base}/{product}/logo", admin)).Status.ShouldBe(200);
        (await ProductInCatalogAsync(admin, product)).GetProperty("hasLogo").GetBoolean().ShouldBeFalse();
        File.Exists(productFile).ShouldBeFalse();   // removing the logo deletes its file
        File.Exists(moduleFile).ShouldBeFalse();
        (await Call(HttpMethod.Put, $"{Base}/999999999/logo", admin, new { data = png })).Status.ShouldBe(404);
        File.Exists(Path.Combine(ApiFixture.LogosPath, "product-999999999.png")).ShouldBeFalse();
    }
}
