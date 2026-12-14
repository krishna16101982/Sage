using System.Net.Http.Json;
using System.Text.Json;
using SageUserApi.Tests.Infrastructure;
using Shouldly;

namespace SageUserApi.Tests.IntegrationTests;

/// <summary>The New order form: lists and defaults (master table + settings), saving an order, reading its details.</summary>
[Collection(UserApiFixture.CollectionName)]
public class OrderFormApiTests
{
    private readonly UserApiFixture _fx;
    public OrderFormApiTests(UserApiFixture fx) { _fx = fx; }

    private const string Api = "/api/user";
    private Task<ApiResult> Call(HttpMethod m, string url, object? body = null, string? bearer = null)
        => UserHttp.SendAsync(_fx.CreateClient(), m, url, body, bearer);
    private async Task<string> TokenAsync(SalesUserRow u) => (await UserHttp.LoginAsync(_fx.CreateClient(), u.Username, u.Password)).AccessToken!;
    private static string Unique(string prefix) => $"{prefix}{Guid.NewGuid():N}"[..20];

    private async Task<long> PlanAsync(decimal price = 1000m, decimal cost = 600m)
    {
        var categoryId = await _fx.Db.ExecuteScalarAsync<long>("INSERT dbo.ProductCategories (Code, Name) OUTPUT INSERTED.Id VALUES (@c, @n)",
            new[] { TestDb.P("@c", Unique("Cat")), TestDb.P("@n", Unique("Category ")) });
        var productId = await _fx.Db.ExecuteScalarAsync<long>("INSERT dbo.Products (CategoryId, Code, Name) OUTPUT INSERTED.Id VALUES (@cat, @c, @n)",
            new[] { TestDb.P("@cat", categoryId), TestDb.P("@c", Unique("Prd")), TestDb.P("@n", Unique("Product ")) });
        return await _fx.Db.ExecuteScalarAsync<long>(
            "INSERT dbo.ProductPlans (ProductId, Name, DurationUnit, DurationCount, Price, Cost) OUTPUT INSERTED.Id VALUES (@p, N'Yearly', 'Year', 1, @pr, @co)",
            new[] { TestDb.P("@p", productId), TestDb.P("@pr", price), TestDb.P("@co", cost) });
    }

    private async Task<Guid> CustomerAsync(string token)
    {
        var res = await Call(HttpMethod.Post, $"{Api}/customers", new { name = Unique("Absoft "), state = "Maharashtra", city = "Mumbai" }, token);
        res.Status.ShouldBe(201, res.Root.ToString());
        return res.Data.GetProperty("id").GetGuid();
    }

    private static int DefaultId(JsonElement options, string list)
        => options.GetProperty(list).EnumerateArray().Single(o => o.GetProperty("isDefault").GetBoolean()).GetProperty("id").GetInt32();

    private static int IdOf(JsonElement options, string list, string name)
        => options.GetProperty(list).EnumerateArray().Single(o => o.GetProperty("name").GetString() == name).GetProperty("id").GetInt32();

    private static Dictionary<string, object?> Order(Guid customerId, long planId, JsonElement options, Action<Dictionary<string, object?>>? change = null)
    {
        var body = new Dictionary<string, object?>
        {
            ["customerId"] = customerId, ["planId"] = planId, ["quantity"] = 11, ["discountAmount"] = 1100m,
            ["startDate"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            ["gstPercent"] = 18m, ["freeMonths"] = 2,
            ["billingFrequencyId"] = DefaultId(options, "billingFrequencies"), ["billingMethodId"] = DefaultId(options, "billingMethods"),
            ["paymentMethodId"] = DefaultId(options, "paymentMethods"), ["paymentTermId"] = IdOf(options, "paymentTerms", "Net 30"),
            ["currencyId"] = DefaultId(options, "currencies"),
            ["primaryContact"] = new { name = "Mr. Abhishek Awasthi", designation = "Founder & CEO", email = "abhi@absoft.example.com", phone = "9984818226" },
            ["billingSameAsPrimary"] = true,
            ["billToAddress"] = "Floor 2, WeWork, Vaswani Chambers, Annie Besant Road, Mumbai 400030",
            ["wording"] = new
            {
                signReturnLine = "Sign and return to i2k2 Networks Pvt Ltd",
                orderNotes = "Custom note <b>for this order</b> <span style=\"color:#C62828\">only</span>. <script>alert(1)</script>",
                freeMonthNote = "This order includes 2 free months at no cost as a one-time offering.",
                productTitle = "Sales Navigator Advanced",
                taxInformation = "Tax Information: 18% GST will be applicable.",
                signatureClauses = "Clause one.\nClause two.",
                footer = "Thank you.\ni2k2 Networks Proprietary and Confidential"
            }
        };
        change?.Invoke(body);
        return body;
    }

    [Fact]
    public async Task Options_ListActiveMasterValues_WithOneDefaultEach_AndSettings()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var res = await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token);
        res.Status.ShouldBe(200, res.Root.ToString());
        res.Data.GetProperty("defaultGstPercent").GetDecimal().ShouldBe(18m);
        res.Data.GetProperty("maxFreeMonths").GetInt32().ShouldBe(12);
        var wording = res.Data.GetProperty("wording");
        wording.GetProperty("signReturnLine").GetString().ShouldBe("Sign and return to i2k2 Networks Pvt Ltd");
        wording.GetProperty("freeMonthNote").GetString()!.ShouldContain("{freeMonths}");
        wording.GetProperty("taxInformation").GetString()!.ShouldContain("{gstPercent}%");
        wording.GetProperty("signatureClauses").GetString()!.Split('\n').Length.ShouldBe(5);
        foreach (var list in new[] { "billingFrequencies", "billingMethods", "paymentMethods", "paymentTerms", "currencies" })
            res.Data.GetProperty(list).EnumerateArray().Count(o => o.GetProperty("isDefault").GetBoolean()).ShouldBe(1, list);
        string[] Names(string list) => res.Data.GetProperty(list).EnumerateArray().Select(o => o.GetProperty("name").GetString()!).ToArray();
        Names("billingFrequencies").ShouldBe(new[] { "Annual", "Half Yearly", "Quarterly", "Monthly" });
        Names("billingMethods").ShouldBe(new[] { "Pay Upfront", "Pay in Arrears" });
        Names("paymentMethods").ShouldBe(new[] { "Invoice", "Credit card", "Bank transfer" });
        Names("paymentTerms").Take(5).ShouldBe(new[] { "Immediate", "Net 15", "Net 30", "Net 45", "Net 60" });
        Names("currencies").ShouldBe(new[] { "INR", "USD", "GBP", "EUR" });
        // Paid months come from the database list (code = months).
        Names("paidMonths").ShouldBe(new[] { "1 month", "3 months (Quarterly)", "6 months (Half Yearly)", "12 months", "24 months", "36 months" });
        res.Data.GetProperty("paidMonths").EnumerateArray().Select(o => o.GetProperty("code").GetString()).ShouldBe(new[] { "1", "3", "6", "12", "24", "36" });
        (await Call(HttpMethod.Get, $"{Api}/order-form/options")).Status.ShouldBe(401);
    }

    [Fact]
    public async Task CreateOrder_SavesTax_FreeMonths_Terms_AndContacts_InTheSalesTable()
    {
        var manager = await SalesData.CreateAsync(_fx.Db);
        var person = await SalesData.CreateAsync(_fx.Db, "SalesPerson", manager);
        var token = await TokenAsync(person);
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var plan = await PlanAsync(price: 1000m, cost: 600m);
        var customer = await CustomerAsync(token);

        var res = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options), token);
        res.Status.ShouldBe(201, res.Root.ToString());
        res.FirstMessage.ShouldStartWith("Quotation QT-");       // every order form is saved as a quotation first
        var sale = res.Data;
        // Same price-list rules as a simple sale: 11 x 1000 = 11000, discount 1100 -> 9900.
        sale.GetProperty("listAmount").GetDecimal().ShouldBe(11000m);
        sale.GetProperty("saleAmount").GetDecimal().ShouldBe(9900m);
        // 1 year + 2 free months.
        var start = DateOnly.FromDateTime(DateTime.UtcNow);
        sale.GetProperty("renewalDate").GetString().ShouldBe(start.AddYears(1).AddMonths(2).ToString("yyyy-MM-dd"));

        var id = sale.GetProperty("id").GetGuid();
        var details = await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: token);
        details.Status.ShouldBe(200, details.Root.ToString());
        var d = details.Data;
        d.GetProperty("hasOrderForm").GetBoolean().ShouldBeTrue();
        d.GetProperty("gstPercent").GetDecimal().ShouldBe(18m);
        d.GetProperty("taxAmount").GetDecimal().ShouldBe(1782m);           // 18% of 9900
        d.GetProperty("totalAmount").GetDecimal().ShouldBe(11682m);
        d.GetProperty("freeMonths").GetInt32().ShouldBe(2);
        d.GetProperty("billingFrequency").GetString().ShouldBe("Annual");
        d.GetProperty("paymentTerm").GetString().ShouldBe("Net 30");
        d.GetProperty("currency").GetString().ShouldBe("INR");
        d.GetProperty("primaryContact").GetProperty("designation").GetString().ShouldBe("Founder & CEO");
        d.GetProperty("billingContact").GetProperty("email").GetString().ShouldBe("abhi@absoft.example.com");   // same as primary
        d.GetProperty("billToAddress").GetString()!.ShouldStartWith("Floor 2, WeWork");
        // The wording is kept as sent for this order: the editor's formatting stays, any other tag becomes plain text.
        var w = d.GetProperty("wording");
        w.GetProperty("orderNotes").GetString().ShouldBe("Custom note <b>for this order</b> <span style=\"color:#c62828\">only</span>. &lt;script&gt;alert(1)&lt;/script&gt;");
        w.GetProperty("freeMonthNote").GetString()!.ShouldContain("2 free months");
        w.GetProperty("signatureClauses").GetString().ShouldBe("Clause one.\nClause two.");
        w.GetProperty("extraItemTitle").ValueKind.ShouldBe(JsonValueKind.Null);

        // The manager sees it too; another seller does not.
        (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: await TokenAsync(manager))).Status.ShouldBe(200);
        (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: await TokenAsync(await SalesData.CreateAsync(_fx.Db)))).Status.ShouldBe(404);
        // The sale is an ordinary sale everywhere else.
        (await Call(HttpMethod.Get, $"{Api}/sales/{id}", bearer: token)).Data.GetProperty("saleNumber").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task I2k2SignIn_KeepsThePocWithTheOrder_TheI2k2Manager_ElseTheSignedInUser_NeverTheSageManager()
    {
        // The seller has a Sage manager; with i2k2 sign-in that manager is not the POC.
        var manager = await SalesData.CreateAsync(_fx.Db);
        var person = await SalesData.CreateAsync(_fx.Db, "SalesPerson", manager);
        string email = $"{person.Username}@sales.example.com";
        var sageToken = await TokenAsync(person);
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: sageToken)).Data;
        var plan = await PlanAsync();
        var customer = await CustomerAsync(sageToken);

        // Sage sign-in: nothing kept (the PDF shows the Sage manager, as before).
        var sageOrder = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options), sageToken);
        sageOrder.Status.ShouldBe(201, sageOrder.Root.ToString());
        (await PocOf(sageOrder.Data.GetProperty("id").GetGuid())).ShouldBe((null, null));

        var stub = new I2k2Stub();
        await using var factory = I2k2Stub.Factory(_fx, stub);
        async Task<Guid> OrderThroughI2k2(string loginAnswer)
        {
            stub.Reply = (page, _) => (System.Net.HttpStatusCode.OK, loginAnswer);
            var c = I2k2Stub.Client(factory);
            var login = await UserHttp.LoginAsync(c, email, "i2k2-password");
            login.Status.ShouldBe(200, login.Root.ToString());
            var res = await UserHttp.SendAsync(c, HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options), login.AccessToken);
            res.Status.ShouldBe(201, res.Root.ToString());
            return res.Data.GetProperty("id").GetGuid();
        }

        // i2k2 gives no manager (manager_id 0): the signed-in user's own i2k2 name and email.
        var own = await OrderThroughI2k2(I2k2Stub.LoginSuccess(email));
        (await PocOf(own)).ShouldBe(("testapi2", email));

        // i2k2 gives the manager: the manager.
        var withManager = await OrderThroughI2k2(I2k2Stub.LoginSuccess(email).Replace(
            "\"manager_id\":\"0\"", "\"manager_id\":\"12\",\"manager_name\":\"Neha Kapoor\",\"manager_email\":\"neha.kapoor@i2k2.example.com\""));
        (await PocOf(withManager)).ShouldBe(("Neha Kapoor", "neha.kapoor@i2k2.example.com"));
    }

    private async Task<(string?, string?)> PocOf(Guid saleId)
    {
        string? name = await _fx.Db.ExecuteScalarAsync<string>("SELECT PocName FROM dbo.Sales WHERE PublicId = @id", new[] { TestDb.P("@id", saleId) });
        string? email = await _fx.Db.ExecuteScalarAsync<string>("SELECT PocEmail FROM dbo.Sales WHERE PublicId = @id", new[] { TestDb.P("@id", saleId) });
        return (name, email);
    }

    [Fact]
    public async Task SeatPricedPlan_CatalogHasThisYearsRanges_AndTheOrderUsesTheRangeForTheSeats()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var plan = await PlanAsync(price: 1000m, cost: 600m);
        await _fx.Db.ExecuteNonQueryAsync(
            "UPDATE dbo.ProductPlans SET IncludedItemTitle = N'Sales Navigator Team Link Extend Seat', IncludedItemDescription = N'{totalMonths} months 1000 Team Link Extend seats' WHERE Id = @p",
            new[] { TestDb.P("@p", plan) });
        var india = DateTime.UtcNow.AddMinutes(330);
        int fy = india.Month >= 4 ? india.Year + 1 : india.Year;
        // This year: 1-9 at 111578, 10-19 at 107116 (cost 90000), 20+ at 100000. Last year is ignored.
        await _fx.Db.ExecuteNonQueryAsync(
            "INSERT dbo.ProductPlanSeatPrices (PlanId, FiscalYear, MinSeats, MaxSeats, Price, Cost) VALUES " +
            "(@p, @fy, 1, 9, 111578, NULL), (@p, @fy, 10, 19, 107116, 90000), (@p, @fy, 20, NULL, 100000, NULL), (@p, @fy - 1, 1, NULL, 5, NULL); UPDATE dbo.ProductPlans SET PriceType = 'SeatRanges' WHERE Id = @p",
            new[] { TestDb.P("@p", plan), TestDb.P("@fy", fy) });

        var catalogPlan = (await Call(HttpMethod.Get, $"{Api}/catalog", bearer: token)).Data.EnumerateArray()
            .SelectMany(c => c.GetProperty("products").EnumerateArray()).SelectMany(p => p.GetProperty("plans").EnumerateArray())
            .Single(p => p.GetProperty("id").GetInt64() == plan);
        catalogPlan.GetProperty("hasSeatPrices").GetBoolean().ShouldBeTrue();
        catalogPlan.GetProperty("includedItemTitle").GetString().ShouldBe("Sales Navigator Team Link Extend Seat");
        catalogPlan.GetProperty("includedItemDescription").GetString().ShouldBe("{totalMonths} months 1000 Team Link Extend seats");
        catalogPlan.GetProperty("priceFiscalYear").GetInt32().ShouldBe(fy);
        var ranges = catalogPlan.GetProperty("seatPrices");
        ranges.GetArrayLength().ShouldBe(3);
        ranges[0].GetProperty("cost").GetDecimal().ShouldBe(600m);          // blank cost = the plan's cost
        ranges[1].GetProperty("cost").GetDecimal().ShouldBe(90000m);
        ranges[2].GetProperty("maxSeats").ValueKind.ShouldBe(JsonValueKind.Null);

        // 11 seats -> the 10-19 range: 11 x 107116 = 1178276, less the 1100 discount.
        var res = await Call(HttpMethod.Post, $"{Api}/order-form", Order(await CustomerAsync(token), plan, options), token);
        res.Status.ShouldBe(201, res.Root.ToString());
        res.Data.GetProperty("listAmount").GetDecimal().ShouldBe(1178276m);
        res.Data.GetProperty("saleAmount").GetDecimal().ShouldBe(1177176m);
        var d = (await Call(HttpMethod.Get, $"{Api}/order-form/{res.Data.GetProperty("id").GetGuid()}", bearer: token)).Data;
        d.GetProperty("priceFiscalYear").GetInt32().ShouldBe(fy);
        d.GetProperty("priceSeatRange").GetString().ShouldBe("10-19");

        // The order form PDF was saved by order number when the order was saved, and opens for the seller.
        var saleId = res.Data.GetProperty("id").GetGuid();
        var saleNumber = res.Data.GetProperty("saleNumber").GetString()!;
        var saved = Path.Combine(UserApiFixture.OrderFormsPath, saleNumber, saleNumber + ".pdf");
        File.Exists(saved).ShouldBeTrue(saved);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Api}/order-form/{saleId}/pdf?download=true");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        using var pdf = await _fx.CreateClient().SendAsync(request);
        pdf.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
        pdf.Content.Headers.ContentType!.MediaType.ShouldBe("application/pdf");
        pdf.Content.Headers.ContentDisposition!.FileName!.Trim('"').ShouldBe(saleNumber + ".pdf");
        var bytes = await pdf.Content.ReadAsByteArrayAsync();
        System.Text.Encoding.ASCII.GetString(bytes, 0, 5).ShouldBe("%PDF-");
        bytes.ShouldBe(await File.ReadAllBytesAsync(saved));

        // Another seller cannot open it.
        using var other = new HttpRequestMessage(HttpMethod.Get, $"{Api}/order-form/{saleId}/pdf");
        other.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", await TokenAsync(await SalesData.CreateAsync(_fx.Db)));
        (await _fx.CreateClient().SendAsync(other)).StatusCode.ShouldBe(System.Net.HttpStatusCode.NotFound);

        // The same order as a Word file ({saleNumber}.docx), made now: a valid document with the order's words.
        using var wordRequest = new HttpRequestMessage(HttpMethod.Get, $"{Api}/order-form/{saleId}/word");
        wordRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        using var word = await _fx.CreateClient().SendAsync(wordRequest);
        word.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
        word.Content.Headers.ContentType!.MediaType.ShouldBe(WordType);
        word.Content.Headers.ContentDisposition!.FileName!.Trim('"').ShouldBe(saleNumber + ".docx");
        string text = WordText(await word.Content.ReadAsByteArrayAsync());
        text.ShouldContain("Quotation for:");                    // not approved yet
        text.ShouldContain("Estimated Order Total (INR):");
        text.ShouldContain("Custom note for this order only.");
    }

    private const string WordType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    /// <summary>Opens a .docx, checks it against the Word schema (so Word opens it) and returns its text.</summary>
    private static string WordText(byte[] _docx)
    {
        using var ms = new MemoryStream(_docx);
        using var doc = DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(ms, false);
        var errors = new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(doc).Select(e => $"{e.Path?.XPath}: {e.Description}").ToList();
        errors.ShouldBeEmpty(string.Join("\n", errors));
        return string.Join(" ", doc.MainDocumentPart!.Document.Body!.Descendants<DocumentFormat.OpenXml.Wordprocessing.Paragraph>().Select(p => p.InnerText));
    }

    private static object Preview(Action<Dictionary<string, object?>>? change = null)
    {
        var body = new Dictionary<string, object?>
        {
            ["customerName"] = "Glacier Solutions Pvt Ltd", ["productCode"] = "LinkedIn",
            ["orderDate"] = "2026-11-24", ["startDate"] = "2026-11-24", ["endDate"] = "2027-12-23", ["termMonths"] = 13, ["freeMonths"] = 1,
            ["primaryContact"] = new { name = "Mr. Vihaan Mishra", designation = "IT Head", email = "vihaan@glacier.example.com", phone = "9999910161" },
            ["billingFrequency"] = "Annual", ["billingMethod"] = "Pay Upfront", ["paymentMethod"] = "Invoice", ["paymentTerm"] = "Net 15", ["currency"] = "INR",
            ["quantity"] = 10, ["unitPrice"] = 100m, ["listAmount"] = 1000m, ["discountAmount"] = 50m, ["saleAmount"] = 950m,
            ["gstPercent"] = 18m, ["taxAmount"] = 171m, ["totalAmount"] = 1121m, ["includedItemQuantity"] = 1000,
            ["wording"] = new
            {
                signReturnLine = "<b>Sign and return</b> to i2k2 Networks Pvt Ltd",
                freeMonthNote = "This order includes 1 free months.",
                extraItemTitle = "Sales Navigator Team Link Extend Seat",
                productTitle = "Sales Navigator Advanced",
                periodLine = "24th-November-2026 to 23rd-December-2027",
                signatureClauses = "<span style=\"background-color:#fff176\">I acknowledge</span> and confirm.\nOrder Cancellation: not allowed.",
                footer = "Thank you."
            }
        };
        change?.Invoke(body);
        return body;
    }

    [Fact]
    public async Task Preview_PrintsTheUnsavedForm_AsPdfOrWord_AndSavesNothing()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        int salesBefore = await _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Sales");

        async Task<HttpResponseMessage> Post(string query, object body, string? bearer)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"{Api}/order-form/preview{query}") { Content = JsonContent.Create(body) };
            if (bearer != null) request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearer);
            return await _fx.CreateClient().SendAsync(request);
        }

        using var pdf = await Post("?format=pdf&download=true", Preview(), token);
        pdf.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, await pdf.Content.ReadAsStringAsync());
        pdf.Content.Headers.ContentType!.MediaType.ShouldBe("application/pdf");
        pdf.Content.Headers.ContentDisposition!.FileName!.Trim('"').ShouldBe("OrderForm_Glacier_Solutions_Pvt_Ltd_2026-11-24.pdf");
        System.Text.Encoding.ASCII.GetString(await pdf.Content.ReadAsByteArrayAsync(), 0, 5).ShouldBe("%PDF-");

        // Preview PDF (no download) opens in the browser.
        using var inline = await Post("?format=pdf", Preview(), token);
        inline.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("inline");

        using var word = await Post("?format=word&download=true", Preview(), token);
        word.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, await word.Content.ReadAsStringAsync());
        word.Content.Headers.ContentType!.MediaType.ShouldBe(WordType);
        word.Content.Headers.ContentDisposition!.FileName!.Trim('"').ShouldBe("OrderForm_Glacier_Solutions_Pvt_Ltd_2026-11-24.docx");
        string text = WordText(await word.Content.ReadAsByteArrayAsync());
        foreach (var expected in new[] { "Order form for: Glacier Solutions Pvt Ltd", "Sign and return to i2k2 Networks Pvt Ltd", "Mr. Vihaan Mishra",
                                         "Term: 13 months", "Sales Navigator Team Link Extend Seat", "After 5% Discount", "1,121.00",
                                         "I acknowledge and confirm.", "1 free month.", "Thank you." })
            text.ShouldContain(expected);
        text.ShouldNotContain("One Time Charge");

        // A One Time Charge gets its own line before the tax.
        using var withOtc = await Post("?format=word&download=true", Preview(b => b["otcAmount"] = 500m), token);
        withOtc.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, await withOtc.Content.ReadAsStringAsync());
        WordText(await withOtc.Content.ReadAsByteArrayAsync()).ShouldContain("One Time Charge (OTC):");

        // Wrong values are refused; signed out is refused; nothing was saved.
        using var noCompany = await Post("?format=pdf", Preview(b => b["customerName"] = " "), token);
        noCompany.StatusCode.ShouldBe(System.Net.HttpStatusCode.BadRequest);
        (await noCompany.Content.ReadAsStringAsync()).ShouldContain("Choose a company first.");
        (await Post("?format=xls", Preview(), token)).StatusCode.ShouldBe(System.Net.HttpStatusCode.BadRequest);
        (await Post("?format=pdf", Preview(b => b["quantity"] = 0), token)).StatusCode.ShouldBe(System.Net.HttpStatusCode.BadRequest);
        (await Post("?format=pdf", Preview(), null)).StatusCode.ShouldBe(System.Net.HttpStatusCode.Unauthorized);
        (await _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Sales")).ShouldBe(salesBefore);
    }

    /// <summary>A valid 1 x 1 PNG (transparent), used as an uploaded product logo.</summary>
    private static readonly byte[] TinyPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

    [Fact]
    public async Task ProductWithModules_NeedsAModule_ShowsIt_AndPrintsTheUploadedLogo()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var plan = await PlanAsync();
        long product = await _fx.Db.ExecuteScalarAsync<long>("SELECT ProductId FROM dbo.ProductPlans WHERE Id = @id", new[] { TestDb.P("@id", plan) });
        long it = await _fx.Db.ExecuteScalarAsync<long>("INSERT dbo.ProductModules (ProductId, Name, SortOrder) OUTPUT INSERTED.Id VALUES (@p, N'IT Service', 1)", new[] { TestDb.P("@p", product) });
        long off = await _fx.Db.ExecuteScalarAsync<long>("INSERT dbo.ProductModules (ProductId, Name, SortOrder, IsActive) OUTPUT INSERTED.Id VALUES (@p, N'Old module', 2, 0)", new[] { TestDb.P("@p", product) });
        // The Admin Panel saves the logo as a file in the logo folder and its path in the database (DDL 044).
        Directory.CreateDirectory(UserApiFixture.LogosPath);
        File.WriteAllBytes(Path.Combine(UserApiFixture.LogosPath, $"product-{product}.png"), TinyPng);
        await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.Products SET LogoPath = @path, Logo = NULL, LogoUpdatedAtUtc = SYSUTCDATETIME() WHERE Id = @p",
            new[] { TestDb.P("@path", $"product-{product}.png"), TestDb.P("@p", product) });
        static bool HasTheLogo(DocumentFormat.OpenXml.Packaging.WordprocessingDocument doc) => doc.MainDocumentPart!.ImageParts.Any(ip =>
        {
            using var stream = ip.GetStream();
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return copy.ToArray().SequenceEqual(TinyPng);
        });

        // The catalog lists the active modules of the product.
        var catalogProduct = (await Call(HttpMethod.Get, $"{Api}/catalog", bearer: token)).Data.EnumerateArray()
            .SelectMany(c => c.GetProperty("products").EnumerateArray()).Single(p => p.GetProperty("id").GetInt64() == product);
        catalogProduct.GetProperty("modules").EnumerateArray().Select(m => m.GetProperty("name").GetString()).ShouldBe(new[] { "IT Service" });

        var customer = await CustomerAsync(token);
        var noModule = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options), token);
        noModule.Status.ShouldBe(400);
        noModule.FirstMessage.ShouldBe("Choose the module");
        (await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["moduleId"] = off), token)).Status.ShouldBe(400);

        var res = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["moduleId"] = it), token);
        res.Status.ShouldBe(201, res.Root.ToString());
        var saleId = res.Data.GetProperty("id").GetGuid();
        var details = (await Call(HttpMethod.Get, $"{Api}/order-form/{saleId}", bearer: token)).Data;
        details.GetProperty("moduleId").GetInt64().ShouldBe(it);
        details.GetProperty("moduleName").GetString().ShouldBe("IT Service");
        (await Call(HttpMethod.Get, $"{Api}/sales/{saleId}", bearer: token)).Data.GetProperty("moduleName").GetString().ShouldBe("IT Service");

        // PDF and Word of the saved order, with the uploaded logo.
        async Task<byte[]> Get(string url)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            using var response = await _fx.CreateClient().SendAsync(request);
            response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
            return await response.Content.ReadAsByteArrayAsync();
        }
        System.Text.Encoding.ASCII.GetString(await Get($"{Api}/order-form/{saleId}/pdf?download=true"), 0, 5).ShouldBe("%PDF-");
        using (var doc = DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(new MemoryStream(await Get($"{Api}/order-form/{saleId}/word")), false))
            HasTheLogo(doc).ShouldBeTrue();

        // The unsaved form's preview prints the module's product logo too.
        using var preview = new HttpRequestMessage(HttpMethod.Post, $"{Api}/order-form/preview?format=word&download=true")
        {
            Content = JsonContent.Create(Preview(b => { b["productId"] = product; b["moduleId"] = it; b["productCode"] = "nothing-on-disk"; }))
        };
        preview.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        using var previewResponse = await _fx.CreateClient().SendAsync(preview);
        previewResponse.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, await previewResponse.Content.ReadAsStringAsync());
        using (var doc = DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(new MemoryStream(await previewResponse.Content.ReadAsByteArrayAsync()), false))
            HasTheLogo(doc).ShouldBeTrue();

        // A path whose file is missing prints no logo but still makes the document.
        File.Delete(Path.Combine(UserApiFixture.LogosPath, $"product-{product}.png"));
        using (var doc = DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(new MemoryStream(await Get($"{Api}/order-form/{saleId}/word")), false))
            HasTheLogo(doc).ShouldBeFalse();
    }

    [Fact]
    public async Task OpenPricePlan_TakesTheSellersPrice_AndIsOnlyOnTheOrderForm()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var plan = await PlanAsync(price: 0m, cost: 0m);   // no fixed price: the seller enters it
        await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.ProductPlans SET PriceType = 'Open' WHERE Id = @id", new[] { TestDb.P("@id", plan) });

        IEnumerable<long> Plans(ApiResult r) => r.Data.EnumerateArray().SelectMany(c => c.GetProperty("products").EnumerateArray())
            .SelectMany(p => p.GetProperty("plans").EnumerateArray()).Select(p => p.GetProperty("id").GetInt64());
        Plans(await Call(HttpMethod.Get, $"{Api}/catalog", bearer: token)).ShouldNotContain(plan);              // the simple sale page cannot take a price
        Plans(await Call(HttpMethod.Get, $"{Api}/catalog?orderForm=true", bearer: token)).ShouldContain(plan);

        var customer = await CustomerAsync(token);
        var noPrice = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["discountAmount"] = 0m), token);
        noPrice.Status.ShouldBe(400);
        noPrice.FirstMessage.ShouldBe("Enter the unit price: this plan has no fixed price");

        // 11 seats x 500 for one year (a 1-year plan): list 5500, discount 500 -> 5000.
        var res = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => { b["unitPrice"] = 500m; b["discountAmount"] = 500m; }), token);
        res.Status.ShouldBe(201, res.Root.ToString());
        res.Data.GetProperty("unitPrice").GetDecimal().ShouldBe(500m);
        res.Data.GetProperty("listAmount").GetDecimal().ShouldBe(5500m);
        res.Data.GetProperty("saleAmount").GetDecimal().ShouldBe(5000m);

        // Editing: a new price is taken; without one the edit is refused.
        var saleId = res.Data.GetProperty("id").GetGuid();
        var edited = await Call(HttpMethod.Put, $"{Api}/order-form/{saleId}", Order(customer, plan, options, b => { b["unitPrice"] = 600m; b["discountAmount"] = 0m; }), token);
        edited.Status.ShouldBe(200, edited.Root.ToString());
        edited.Data.GetProperty("listAmount").GetDecimal().ShouldBe(6600m);
        (await Call(HttpMethod.Put, $"{Api}/order-form/{saleId}", Order(customer, plan, options, b => b["discountAmount"] = 0m), token)).Status.ShouldBe(400);

        // A plan with a fixed price ignores a price sent by the page.
        var fixedPlan = await PlanAsync(price: 1000m, cost: 600m);
        var fixedRes = await Call(HttpMethod.Post, $"{Api}/order-form", Order(await CustomerAsync(token), fixedPlan, options, b => { b["unitPrice"] = 1m; b["discountAmount"] = 0m; }), token);
        fixedRes.Status.ShouldBe(201, fixedRes.Root.ToString());
        fixedRes.Data.GetProperty("listAmount").GetDecimal().ShouldBe(11000m);
    }

    [Fact]
    public async Task BasePlusExtraPlan_PricesTheFirstUnitsAsABlock_AndExtraUnitsEach()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        // greytHR Growth: Rs. 4,495 a month for the first 50 employees + Rs. 85 a month for each additional one.
        var plan = await PlanAsync(price: 4495m, cost: 3000m);
        await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.ProductPlans SET DurationUnit = 'Month', IncludedUnits = 50, ExtraUnitPrice = 85, ExtraUnitCost = 40, PriceType = 'BasePlusExtra' WHERE Id = @id",
            new[] { TestDb.P("@id", plan) });

        IEnumerable<JsonElement> Plans(ApiResult r) => r.Data.EnumerateArray().SelectMany(c => c.GetProperty("products").EnumerateArray()).SelectMany(p => p.GetProperty("plans").EnumerateArray());
        Plans(await Call(HttpMethod.Get, $"{Api}/catalog", bearer: token)).Select(p => p.GetProperty("id").GetInt64()).ShouldNotContain(plan);  // the simple sale page
        var catalogPlan = Plans(await Call(HttpMethod.Get, $"{Api}/catalog?orderForm=true", bearer: token)).Single(p => p.GetProperty("id").GetInt64() == plan);
        catalogPlan.GetProperty("includedUnits").GetInt32().ShouldBe(50);
        catalogPlan.GetProperty("extraUnitPrice").GetDecimal().ShouldBe(85m);

        var customer = await CustomerAsync(token);
        // 70 employees, 12 months: (4495 + 20 x 85) x 12 = 74,340.
        var res = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b =>
        {
            b["quantity"] = 70; b["discountAmount"] = 0m; b["durationUnit"] = "Month"; b["durationCount"] = 12; b["freeMonths"] = 0;
        }), token);
        res.Status.ShouldBe(201, res.Root.ToString());
        res.Data.GetProperty("listAmount").GetDecimal().ShouldBe(74340m);
        res.Data.GetProperty("saleAmount").GetDecimal().ShouldBe(74340m);
        res.Data.GetProperty("unitPrice").GetDecimal().ShouldBe(1062m);      // 74,340 / 70
        var saleId = res.Data.GetProperty("id").GetGuid();
        (await _fx.Db.ExecuteScalarAsync<string>("SELECT PriceNote FROM dbo.Sales WHERE PublicId = @id", new[] { TestDb.P("@id", saleId) }))
            .ShouldBe("Rs. 4,495 for the first 50 + Rs. 85 per additional seat (20 additional), per month x 12");
        (await _fx.Db.ExecuteScalarAsync<decimal>("SELECT CostAmount FROM dbo.Sales WHERE PublicId = @id", new[] { TestDb.P("@id", saleId) }))
            .ShouldBe((3000m + 20 * 40m) * 12);

        // 30 employees: only the base price.
        var small = await Call(HttpMethod.Put, $"{Api}/order-form/{saleId}", Order(customer, plan, options, b =>
        {
            b["quantity"] = 30; b["discountAmount"] = 0m; b["durationUnit"] = "Month"; b["durationCount"] = 12; b["freeMonths"] = 0;
        }), token);
        small.Status.ShouldBe(200, small.Root.ToString());
        small.Data.GetProperty("listAmount").GetDecimal().ShouldBe(53940m);   // 4495 x 12
        (await _fx.Db.ExecuteScalarAsync<string>("SELECT PriceNote FROM dbo.Sales WHERE PublicId = @id", new[] { TestDb.P("@id", saleId) }))
            .ShouldBe("Rs. 4,495 for the first 50 + Rs. 85 per additional seat, per month x 12");
    }

    [Fact]
    public async Task Catalog_CarriesTheProductsOwnWording()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var plan = await PlanAsync();
        long product = await _fx.Db.ExecuteScalarAsync<long>("SELECT ProductId FROM dbo.ProductPlans WHERE Id = @id", new[] { TestDb.P("@id", plan) });
        await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.Products SET OrderWording = @w WHERE Id = @p",
            new[] { TestDb.P("@w", "{\"signatureClauses\":\"Own clause one.\\nOwn clause two.\",\"footer\":\"Own footer\"}"), TestDb.P("@p", product) });

        JsonElement Product(ApiResult r) => r.Data.EnumerateArray().SelectMany(c => c.GetProperty("products").EnumerateArray()).Single(p => p.GetProperty("id").GetInt64() == product);
        var withWording = Product(await Call(HttpMethod.Get, $"{Api}/catalog?orderForm=true", bearer: token));
        withWording.GetProperty("wording").GetProperty("signatureClauses").GetString().ShouldBe("Own clause one.\nOwn clause two.");
        withWording.GetProperty("wording").GetProperty("footer").GetString().ShouldBe("Own footer");
        withWording.GetProperty("wording").GetProperty("orderNotes").ValueKind.ShouldBe(JsonValueKind.Null);   // the general text is used

        // A product without its own wording.
        var plain = await PlanAsync();
        long plainProduct = await _fx.Db.ExecuteScalarAsync<long>("SELECT ProductId FROM dbo.ProductPlans WHERE Id = @id", new[] { TestDb.P("@id", plain) });
        (await Call(HttpMethod.Get, $"{Api}/catalog?orderForm=true", bearer: token)).Data.EnumerateArray().SelectMany(c => c.GetProperty("products").EnumerateArray())
            .Single(p => p.GetProperty("id").GetInt64() == plainProduct).GetProperty("wording").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Catalog_ListsProductsWithoutPlans_OnlyWhenAsked()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var plan = await PlanAsync();
        long category = await _fx.Db.ExecuteScalarAsync<long>(
            "SELECT p.CategoryId FROM dbo.ProductPlans pl JOIN dbo.Products p ON p.Id = pl.ProductId WHERE pl.Id = @id", new[] { TestDb.P("@id", plan) });
        long empty = await _fx.Db.ExecuteScalarAsync<long>("INSERT dbo.Products (CategoryId, Code, Name) OUTPUT INSERTED.Id VALUES (@c, @code, N'Zoho no plans')",
            new[] { TestDb.P("@c", category), TestDb.P("@code", Unique("Zoho")) });

        IEnumerable<JsonElement> Products(ApiResult r) => r.Data.EnumerateArray().Where(c => c.GetProperty("id").GetInt64() == category).SelectMany(c => c.GetProperty("products").EnumerateArray());

        // The old sale page's catalog: only what can be sold.
        Products(await Call(HttpMethod.Get, $"{Api}/catalog", bearer: token)).Select(p => p.GetProperty("id").GetInt64()).ShouldNotContain(empty);
        // The order form's: the product too, with no plans (shown greyed out).
        var withEmpty = Products(await Call(HttpMethod.Get, $"{Api}/catalog?orderForm=true", bearer: token)).ToList();
        withEmpty.Single(p => p.GetProperty("id").GetInt64() == empty).GetProperty("plans").GetArrayLength().ShouldBe(0);
        withEmpty.Count(p => p.GetProperty("plans").GetArrayLength() > 0).ShouldBe(1);
    }

    [Fact]
    public async Task CreateOrder_RefusesWrongValues_AndSavesNothing()
    {
        var person = await SalesData.CreateAsync(_fx.Db);
        var token = await TokenAsync(person);
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var plan = await PlanAsync();
        var customer = await CustomerAsync(token);
        int Count() => _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Sales WHERE SalesUserId = @u", new[] { TestDb.P("@u", person.Id) }).Result;

        (await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["gstPercent"] = 30m), token)).Status.ShouldBe(400);
        (await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["primaryContact"] = new { name = "" }), token)).Status.ShouldBe(400);
        (await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["primaryContact"] = new { name = "A", email = "not-an-email" }), token)).Status.ShouldBe(400);
        // A list value of the wrong list, and too many free months: the procedure refuses before anything is saved.
        var wrongList = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["paymentTermId"] = DefaultId(options, "billingMethods")), token);
        wrongList.Status.ShouldBe(400);
        wrongList.FirstMessage.ShouldBe("Choose a payment term from the list");
        var tooMany = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["freeMonths"] = 13), token);
        tooMany.Status.ShouldBe(400);
        tooMany.FirstMessage.ShouldContain("between 0 and 12");
        // Price-list rules from usp_Sale_Create still apply (discount above the list amount).
        (await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["discountAmount"] = 999999m), token)).Status.ShouldBe(400);
        Count().ShouldBe(0);
    }

    [Fact]
    public async Task PaidMonths_OneThreeOrSix_PriceAYearlyPlanForThatPartOfTheYear()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var plan = await PlanAsync(price: 1200m, cost: 600m);
        var customer = await CustomerAsync(token);
        var start = DateOnly.FromDateTime(DateTime.UtcNow);

        // 1 month, 3 months (one quarter), 6 months (half yearly) of a 1200-a-year plan: 100, 300, 600 per seat.
        foreach (var (unit, count, unitPrice, months) in new[] { ("Month", 1, 100m, 1), ("Quarter", 1, 300m, 3), ("Month", 6, 600m, 6) })
        {
            var res = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b =>
            {
                b["durationUnit"] = unit; b["durationCount"] = count; b["discountAmount"] = 0m; b["freeMonths"] = 0;
            }), token);
            res.Status.ShouldBe(201, res.Root.ToString());
            res.Data.GetProperty("unitPrice").GetDecimal().ShouldBe(unitPrice, unit + count);
            res.Data.GetProperty("listAmount").GetDecimal().ShouldBe(unitPrice * 11, unit + count);
            res.Data.GetProperty("renewalDate").GetString().ShouldBe(start.AddMonths(months).ToString("yyyy-MM-dd"));
        }
    }

    [Fact]
    public async Task SalePrice_ReplacesTheUnitPriceInEveryAmount_AndTheOtcIsTaxedWithIt()
    {
        var person = await SalesData.CreateAsync(_fx.Db);
        var token = await TokenAsync(person);
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var plan = await PlanAsync(price: 1000m, cost: 600m);
        var customer = await CustomerAsync(token);

        // Unit price 1000 a year, Sale price 800: 11 x 800 = 8800, 10% off (880) -> 7920; OTC 5000;
        // GST 18% on 7920 + 5000 = 2325.60; total 7920 + 5000 + 2325.60 = 15245.60.
        var res = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b =>
        {
            b["salePrice"] = 800m; b["discountAmount"] = 880m; b["otcAmount"] = 5000m;
        }), token);
        res.Status.ShouldBe(201, res.Root.ToString());
        var id = res.Data.GetProperty("id").GetGuid();
        res.Data.GetProperty("unitPrice").GetDecimal().ShouldBe(800m);
        res.Data.GetProperty("listAmount").GetDecimal().ShouldBe(8800m);
        res.Data.GetProperty("discountAmount").GetDecimal().ShouldBe(880m);
        res.Data.GetProperty("saleAmount").GetDecimal().ShouldBe(7920m);
        var d = (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: token)).Data;
        d.GetProperty("priceListUnitPrice").GetDecimal().ShouldBe(1000m);   // shown only
        d.GetProperty("otcAmount").GetDecimal().ShouldBe(5000m);
        d.GetProperty("taxAmount").GetDecimal().ShouldBe(2325.60m);
        d.GetProperty("totalAmount").GetDecimal().ShouldBe(15245.60m);

        // Edit: the Sale price is per plan term like the Unit price (2 years = x2), no discount, no OTC.
        var edited = await Call(HttpMethod.Put, $"{Api}/order-form/{id}", Order(customer, plan, options, b =>
        {
            b["salePrice"] = 800m; b["discountAmount"] = 0m; b["otcAmount"] = 0m; b["durationUnit"] = "Year"; b["durationCount"] = 2;
        }), token);
        edited.Status.ShouldBe(200, edited.Root.ToString());
        edited.Data.GetProperty("unitPrice").GetDecimal().ShouldBe(1600m);
        edited.Data.GetProperty("listAmount").GetDecimal().ShouldBe(17600m);
        d = (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: token)).Data;
        d.GetProperty("priceListUnitPrice").GetDecimal().ShouldBe(2000m);
        d.GetProperty("otcAmount").GetDecimal().ShouldBe(0m);
        d.GetProperty("totalAmount").GetDecimal().ShouldBe(20768m);           // 17600 + 18%

        // Without a Sale price the price list's applies again.
        edited = await Call(HttpMethod.Put, $"{Api}/order-form/{id}", Order(customer, plan, options, b => b["discountAmount"] = 0m), token);
        edited.Status.ShouldBe(200, edited.Root.ToString());
        edited.Data.GetProperty("unitPrice").GetDecimal().ShouldBe(1000m);
        (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: token)).Data.GetProperty("priceListUnitPrice").GetDecimal().ShouldBe(1000m);

        // Never 0: a Sale price of 0, a discount that leaves nothing, a negative OTC.
        int Count() => _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Sales WHERE SalesUserId = @u", new[] { TestDb.P("@u", person.Id) }).Result;
        var zero = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["salePrice"] = 0m), token);
        zero.Status.ShouldBe(400);
        zero.FirstMessage.ShouldBe("The sale price must be more than 0.");
        var nothingLeft = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["discountAmount"] = 11000m), token);
        nothingLeft.Status.ShouldBe(400);
        nothingLeft.FirstMessage.ShouldBe("The amount after the discount must be more than 0");
        (await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["otcAmount"] = -1m), token)).Status.ShouldBe(400);
        Count().ShouldBe(1);
    }

    [Fact]
    public async Task FreeMonthNote_IsDropped_WithoutFreeMonths()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var res = await Call(HttpMethod.Post, $"{Api}/order-form", Order(await CustomerAsync(token), await PlanAsync(), options, b => b["freeMonths"] = 0), token);
        res.Status.ShouldBe(201, res.Root.ToString());
        var w = (await Call(HttpMethod.Get, $"{Api}/order-form/{res.Data.GetProperty("id").GetGuid()}", bearer: token)).Data.GetProperty("wording");
        w.GetProperty("freeMonthNote").ValueKind.ShouldBe(JsonValueKind.Null);
        w.GetProperty("signReturnLine").GetString().ShouldBe("Sign and return to i2k2 Networks Pvt Ltd");
    }

    [Fact]
    public async Task EditOrder_ByTheManager_ChangesEverything_KeepsTheSaleNumber_AndMakesThePdfAgain()
    {
        var manager = await SalesData.CreateAsync(_fx.Db);
        var person = await SalesData.CreateAsync(_fx.Db, "SalesPerson", manager);
        var token = await TokenAsync(person);
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var created = await Call(HttpMethod.Post, $"{Api}/order-form", Order(await CustomerAsync(token), await PlanAsync(price: 1000m), options), token);
        created.Status.ShouldBe(201, created.Root.ToString());
        var id = created.Data.GetProperty("id").GetGuid();
        var saleNumber = created.Data.GetProperty("saleNumber").GetString()!;
        var pdfPath = Path.Combine(UserApiFixture.OrderFormsPath, saleNumber, saleNumber + ".pdf");
        var pdfBefore = await File.ReadAllBytesAsync(pdfPath);

        // The list (a quotation until approved) and the details say it can be edited.
        var listed = (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&quotes=true", bearer: token)).Data.GetProperty("items").EnumerateArray()
            .Single(s => s.GetProperty("id").GetGuid() == id);
        listed.GetProperty("hasOrderForm").GetBoolean().ShouldBeTrue();
        var before = (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: token)).Data;
        before.GetProperty("canEdit").GetBoolean().ShouldBeTrue();
        before.GetProperty("billingFrequencyId").GetInt32().ShouldBe(DefaultId(options, "billingFrequencies"));

        // The manager changes customer, plan, seats, price, term, GST, free months, terms and contacts.
        var managerToken = await TokenAsync(manager);
        var newPlan = await PlanAsync(price: 2000m, cost: 500m);
        var newCustomer = await CustomerAsync(managerToken);
        var start = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        var edited = await Call(HttpMethod.Put, $"{Api}/order-form/{id}", Order(newCustomer, newPlan, options, b =>
        {
            b["quantity"] = 20; b["discountAmount"] = 0m; b["durationUnit"] = "Year"; b["durationCount"] = 2;
            b["startDate"] = start.ToString("yyyy-MM-dd"); b["gstPercent"] = 0m; b["freeMonths"] = 0;
            b["paymentTermId"] = IdOf(options, "paymentTerms", "Net 15");
            b["primaryContact"] = new { name = "Ms. Priya Shah", email = "priya@example.com", phone = "+91 98765-43210" };
        }), managerToken);
        edited.Status.ShouldBe(200, edited.Root.ToString());
        edited.FirstMessage.ShouldBe("Quotation updated.");
        var sale = edited.Data;
        sale.GetProperty("id").GetGuid().ShouldBe(id);
        sale.GetProperty("saleNumber").GetString().ShouldBe(saleNumber);
        sale.GetProperty("sellerId").GetGuid().ShouldBe(person.PublicId);           // still the seller's order
        sale.GetProperty("customerId").GetGuid().ShouldBe(newCustomer);
        // 20 seats x 2000 per year x 2 years = 80000, no discount.
        sale.GetProperty("unitPrice").GetDecimal().ShouldBe(4000m);
        sale.GetProperty("listAmount").GetDecimal().ShouldBe(80000m);
        sale.GetProperty("saleAmount").GetDecimal().ShouldBe(80000m);
        sale.GetProperty("costAmount").GetDecimal().ShouldBe(20000m);
        sale.GetProperty("startDate").GetString().ShouldBe(start.ToString("yyyy-MM-dd"));
        sale.GetProperty("renewalDate").GetString().ShouldBe(start.AddYears(2).ToString("yyyy-MM-dd"));

        var d = (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: token)).Data;
        d.GetProperty("planId").GetInt64().ShouldBe(newPlan);
        d.GetProperty("taxAmount").GetDecimal().ShouldBe(0m);
        d.GetProperty("totalAmount").GetDecimal().ShouldBe(80000m);
        d.GetProperty("freeMonths").GetInt32().ShouldBe(0);
        d.GetProperty("paymentTerm").GetString().ShouldBe("Net 15");
        d.GetProperty("primaryContact").GetProperty("name").GetString().ShouldBe("Ms. Priya Shah");
        d.GetProperty("wording").GetProperty("freeMonthNote").ValueKind.ShouldBe(JsonValueKind.Null);   // no free months now

        // Same file name, new content.
        (await File.ReadAllBytesAsync(pdfPath)).ShouldNotBe(pdfBefore);
        // The change is in the audit log with before and after.
        (await _fx.Db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.AuditLogs WHERE Action = 'UpdateOrder' AND EntityId = @id",
            new[] { TestDb.P("@id", id.ToString()) })).ShouldBe(1);
    }

    [Fact]
    public async Task EditOrder_IsRefused_ForOthers_SimpleSales_CancelledOrders_RequestsWaiting_AndWrongValues()
    {
        var person = await SalesData.CreateAsync(_fx.Db);
        var token = await TokenAsync(person);
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var plan = await PlanAsync();
        var customer = await CustomerAsync(token);
        async Task<Guid> NewOrderAsync()
        {
            var res = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options), token);
            res.Status.ShouldBe(201, res.Root.ToString());
            return res.Data.GetProperty("id").GetGuid();
        }
        Task<ApiResult> Edit(Guid id, Action<Dictionary<string, object?>>? change = null, string? bearer = null)
            => Call(HttpMethod.Put, $"{Api}/order-form/{id}", Order(customer, plan, options, change), bearer ?? token);

        // Someone else's order: not found. Unknown id: not found.
        var id = await NewOrderAsync();
        (await Edit(id, bearer: await TokenAsync(await SalesData.CreateAsync(_fx.Db)))).Status.ShouldBe(404);
        (await Edit(Guid.NewGuid())).Status.ShouldBe(404);

        // Wrong values change nothing.
        (await Edit(id, b => b["gstPercent"] = 30m)).Status.ShouldBe(400);
        var tooMany = await Edit(id, b => b["freeMonths"] = 13);
        tooMany.Status.ShouldBe(400);
        tooMany.FirstMessage.ShouldContain("between 0 and 12");
        (await Edit(id, b => b["discountAmount"] = 999999m)).Status.ShouldBe(400);
        (await _fx.Db.ExecuteScalarAsync<decimal>("SELECT GstPercent FROM dbo.Sales WHERE PublicId = @id", new[] { TestDb.P("@id", id) })).ShouldBe(18m);

        // An old start date is kept as it is, but cannot be moved further back than the company allows.
        await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.Sales SET StartDate = DATEADD(DAY, -400, StartDate), RenewalDate = DATEADD(DAY, -400, RenewalDate) WHERE PublicId = @id", new[] { TestDb.P("@id", id) });
        var oldStart = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-400).ToString("yyyy-MM-dd");
        (await Edit(id, b => b["startDate"] = oldStart)).Status.ShouldBe(200);
        (await Edit(id, b => b["startDate"] = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-401).ToString("yyyy-MM-dd"))).Status.ShouldBe(400);

        // A cancellation request waiting: refused until decided.
        await _fx.Db.ExecuteNonQueryAsync(
            "INSERT dbo.SaleCancelRequests (SaleId, RequestedBySalesUserId, Reason) SELECT Id, SalesUserId, N'Duplicate' FROM dbo.Sales WHERE PublicId = @id",
            new[] { TestDb.P("@id", id) });
        var waiting = await Edit(id);
        waiting.Status.ShouldBe(400);
        waiting.FirstMessage.ShouldContain("cancellation request waiting");
        (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: token)).Data.GetProperty("canEdit").GetBoolean().ShouldBeFalse();

        // Cancelled: refused.
        var cancelledId = await NewOrderAsync();
        await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.Sales SET Status = 'Cancelled', CancelledAtUtc = SYSUTCDATETIME() WHERE PublicId = @id", new[] { TestDb.P("@id", cancelledId) });
        (await Edit(cancelledId)).FirstMessage.ShouldBe("A cancelled order cannot be edited");

        // A sale from the simple New sale page: refused.
        var simple = await Call(HttpMethod.Post, $"{Api}/sales",
            new { customerId = customer, planId = plan, quantity = 1, saleAmount = 1000m, startDate = DateTime.UtcNow.ToString("yyyy-MM-dd") }, token);
        var simpleEdit = await Edit(simple.Data.GetProperty("id").GetGuid());
        simpleEdit.Status.ShouldBe(400);
        simpleEdit.FirstMessage.ShouldBe("Only orders saved with the New order form can be edited");
    }

    [Fact]
    public async Task EditOrder_KeepsTheSeatPricesOfTheOrderDatesFinancialYear()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        var plan = await PlanAsync(price: 1000m, cost: 600m);
        var india = DateTime.UtcNow.AddMinutes(330);
        int fy = india.Month >= 4 ? india.Year + 1 : india.Year;
        // Last year 1-9 at 100 / 10+ at 90; this year 1-9 at 200 / 10+ at 180.
        await _fx.Db.ExecuteNonQueryAsync(
            "INSERT dbo.ProductPlanSeatPrices (PlanId, FiscalYear, MinSeats, MaxSeats, Price, Cost) VALUES " +
            "(@p, @fy - 1, 1, 9, 100, NULL), (@p, @fy - 1, 10, NULL, 90, NULL), (@p, @fy, 1, 9, 200, NULL), (@p, @fy, 10, NULL, 180, NULL); UPDATE dbo.ProductPlans SET PriceType = 'SeatRanges' WHERE Id = @p",
            new[] { TestDb.P("@p", plan), TestDb.P("@fy", fy) });
        var customer = await CustomerAsync(token);
        var created = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => { b["quantity"] = 5; b["discountAmount"] = 0m; }), token);
        created.Status.ShouldBe(201, created.Root.ToString());
        created.Data.GetProperty("listAmount").GetDecimal().ShouldBe(1000m);   // 5 x 200 (this year)
        var id = created.Data.GetProperty("id").GetGuid();

        // Pretend the order was saved last financial year.
        await _fx.Db.ExecuteNonQueryAsync("UPDATE dbo.Sales SET CreatedAtUtc = DATEADD(YEAR, -1, CreatedAtUtc) WHERE PublicId = @id", new[] { TestDb.P("@id", id) });
        var d = (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: token)).Data;
        d.GetProperty("orderFiscalYear").GetInt32().ShouldBe(fy - 1);

        // The Edit page asks for that year's catalog.
        var lastYearPlan = (await Call(HttpMethod.Get, $"{Api}/catalog?fiscalYear={fy - 1}", bearer: token)).Data.EnumerateArray()
            .SelectMany(c => c.GetProperty("products").EnumerateArray()).SelectMany(p => p.GetProperty("plans").EnumerateArray())
            .Single(p => p.GetProperty("id").GetInt64() == plan);
        lastYearPlan.GetProperty("priceFiscalYear").GetInt32().ShouldBe(fy - 1);
        lastYearPlan.GetProperty("seatPrices")[1].GetProperty("price").GetDecimal().ShouldBe(90m);

        // 12 seats, priced with last year's 10+ range: 12 x 90.
        var edited = await Call(HttpMethod.Put, $"{Api}/order-form/{id}", Order(customer, plan, options, b => { b["quantity"] = 12; b["discountAmount"] = 0m; }), token);
        edited.Status.ShouldBe(200, edited.Root.ToString());
        edited.Data.GetProperty("listAmount").GetDecimal().ShouldBe(1080m);
        var after = (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: token)).Data;
        after.GetProperty("priceFiscalYear").GetInt32().ShouldBe(fy - 1);
        after.GetProperty("priceSeatRange").GetString().ShouldBe("10+");
    }

    [Fact]
    public async Task Tracking_IsSavedWithTheOrder_ChangedFromTheList_AndCancelledCancelsTheSale()
    {
        var manager = await SalesData.CreateAsync(_fx.Db);
        var person = await SalesData.CreateAsync(_fx.Db, "SalesPerson", manager);
        var token = await TokenAsync(person);
        var mt = await TokenAsync(manager);
        var options = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: token)).Data;
        options.GetProperty("trackingStatuses").EnumerateArray().Select(t => t.GetProperty("name").GetString())
            .ShouldBe(new[] { "Draft", "Sent to DocuSign", "Signed", "Cancelled" });
        var plan = await PlanAsync();
        var customer = await CustomerAsync(token);

        // A new order is Draft unless chosen; it can never start Cancelled.
        (await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["trackingStatusId"] = 4), token)).Status.ShouldBe(400);
        var created = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options, b => b["trackingStatusId"] = 3), token);
        created.Status.ShouldBe(201, created.Root.ToString());
        created.Data.GetProperty("trackingCode").GetString().ShouldBe("SIGNED");
        var id = created.Data.GetProperty("id").GetGuid();
        // Changed from the list while it is a quotation; the details show it too.
        var sent = await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 2 }, token);
        sent.Status.ShouldBe(200, sent.Root.ToString());
        sent.Data.GetProperty("trackingCode").GetString().ShouldBe("SENT_DOCUSIGN");
        (await Call(HttpMethod.Get, $"{Api}/order-form/{id}", bearer: token)).Data.GetProperty("trackingStatusId").GetInt32().ShouldBe(2);
        // Someone else's order: not found.
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 3 }, await TokenAsync(await SalesData.CreateAsync(_fx.Db)))).Status.ShouldBe(404);

        // Signed: the quotation is approved and is an order from now on; it stays Signed.
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 3 }, token)).Status.ShouldBe(200);
        (await Call(HttpMethod.Put, $"{Api}/quotations/{id}/status", new { status = "Approved" }, token)).Status.ShouldBe(200);
        var listed = (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine", bearer: token)).Data.GetProperty("items").EnumerateArray()
            .Single(s => s.GetProperty("id").GetGuid() == id);
        listed.GetProperty("trackingName").GetString().ShouldBe("Signed");
        listed.GetProperty("totalAmount").GetDecimal().ShouldBe(11682m);     // 9900 + 18% GST
        listed.GetProperty("freeMonths").GetInt32().ShouldBe(2);
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 2 }, token)).Status.ShouldBe(400);

        // Cancelled: a sales person their manager did not allow is refused, and nothing changes.
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 4, reason = "Customer backed out" }, token)).Status.ShouldBe(403);
        // Once allowed, it becomes a cancellation request for the manager.
        (await Call(HttpMethod.Put, $"{Api}/sales/team-members/{person.PublicId}/cancel-permission", new { canRequestCancellation = true }, mt)).Status.ShouldBe(200);
        token = await TokenAsync(person);
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 4 }, token)).Status.ShouldBe(400);   // reason needed
        var requested = await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 4, reason = "Customer backed out" }, token);
        requested.Status.ShouldBe(200, requested.Root.ToString());
        requested.FirstMessage.ShouldContain("Cancellation requested");
        requested.Data.GetProperty("status").GetString().ShouldBe("Active");
        requested.Data.GetProperty("hasPendingCancelRequest").GetBoolean().ShouldBeTrue();

        // An approved quotation (an order) cannot be edited any more; a manager choosing Cancelled cancels the sale.
        var other = await Call(HttpMethod.Post, $"{Api}/order-form", Order(customer, plan, options), mt);
        var otherId = other.Data.GetProperty("id").GetGuid();
        (await Call(HttpMethod.Put, $"{Api}/order-form/{otherId}/tracking", new { trackingStatusId = 3 }, mt)).Status.ShouldBe(200);
        (await Call(HttpMethod.Put, $"{Api}/quotations/{otherId}/status", new { status = "Approved" }, mt)).Status.ShouldBe(200);
        (await Call(HttpMethod.Put, $"{Api}/order-form/{otherId}", Order(customer, plan, options, b => b["quantity"] = 4), mt)).Status.ShouldBe(400);
        var editedAndCancelled = await Call(HttpMethod.Put, $"{Api}/order-form/{otherId}/tracking", new { trackingStatusId = 4, reason = "Duplicate order" }, mt);
        editedAndCancelled.Status.ShouldBe(200, editedAndCancelled.Root.ToString());
        editedAndCancelled.Data.GetProperty("status").GetString().ShouldBe("Cancelled");
        editedAndCancelled.Data.GetProperty("trackingCode").GetString().ShouldBe("CANCELLED");
        editedAndCancelled.Data.GetProperty("cancelReason").GetString().ShouldBe("Duplicate order");
        (await Call(HttpMethod.Put, $"{Api}/order-form/{otherId}/tracking", new { trackingStatusId = 1 }, mt)).Status.ShouldBe(400);
    }

    [Fact]
    public async Task SimpleSale_IsUnchanged_AndHasNoOrderForm()
    {
        var token = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var plan = await PlanAsync();
        var customer = await CustomerAsync(token);
        var sale = await Call(HttpMethod.Post, $"{Api}/sales",
            new { customerId = customer, planId = plan, quantity = 1, saleAmount = 1000m, startDate = DateTime.UtcNow.ToString("yyyy-MM-dd") }, token);
        sale.Status.ShouldBe(201, sale.Root.ToString());
        sale.Data.GetProperty("renewalDate").GetString().ShouldBe(DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1).ToString("yyyy-MM-dd"));

        var details = await Call(HttpMethod.Get, $"{Api}/order-form/{sale.Data.GetProperty("id").GetGuid()}", bearer: token);
        details.Status.ShouldBe(200);
        details.Data.GetProperty("hasOrderForm").GetBoolean().ShouldBeFalse();
        details.Data.GetProperty("taxAmount").GetDecimal().ShouldBe(0m);
        details.Data.GetProperty("totalAmount").GetDecimal().ShouldBe(1000m);
        details.Data.GetProperty("wording").ValueKind.ShouldBe(JsonValueKind.Null);
    }
}
