using System.Text.Json;
using SageUserApi.Tests.Infrastructure;
using Shouldly;

namespace SageUserApi.Tests.IntegrationTests;

/// <summary>
/// Quotations (DDL 056): lead statuses Demo / POC / Proposal; every order form is saved as a quotation (QT number, Pending,
/// not in Order forms; Generate Quote on Proposal leads); its document is tracked to Signed, then the seller or their manager
/// approves it (order number, Order forms, lead Won) or rejects it; log with who and when, and comments.
/// </summary>
[Collection(UserApiFixture.CollectionName)]
public class QuotationsApiTests
{
    private readonly UserApiFixture _fx;
    public QuotationsApiTests(UserApiFixture fx) { _fx = fx; }

    private const string Api = "/api/user";
    private Task<ApiResult> Call(HttpMethod m, string url, object? body = null, string? bearer = null)
        => UserHttp.SendAsync(_fx.CreateClient(), m, url, body, bearer);
    private async Task<string> TokenAsync(SalesUserRow u) => (await UserHttp.LoginAsync(_fx.CreateClient(), u.Username, u.Password)).AccessToken!;
    private static string Unique(string prefix) => $"{prefix}{Guid.NewGuid():N}"[..20];
    private static int StatusId(JsonElement options, string name)
        => options.GetProperty("statuses").EnumerateArray().Single(o => o.GetProperty("name").GetString() == name).GetProperty("id").GetInt32();

    private async Task<long> PlanIdAsync()
    {
        var categoryId = await _fx.Db.ExecuteScalarAsync<long>("INSERT dbo.ProductCategories (Code, Name) OUTPUT INSERTED.Id VALUES (@c, @n)",
            new[] { TestDb.P("@c", Unique("Cat")), TestDb.P("@n", Unique("Category ")) });
        var productId = await _fx.Db.ExecuteScalarAsync<long>("INSERT dbo.Products (CategoryId, Code, Name) OUTPUT INSERTED.Id VALUES (@cat, @c, @n)",
            new[] { TestDb.P("@cat", categoryId), TestDb.P("@c", Unique("Prd")), TestDb.P("@n", Unique("Product ")) });
        return await _fx.Db.ExecuteScalarAsync<long>(
            "INSERT dbo.ProductPlans (ProductId, Name, DurationUnit, DurationCount, Price, Cost) OUTPUT INSERTED.Id VALUES (@p, N'Yearly', 'Year', 1, 1000, 600)",
            new[] { TestDb.P("@p", productId) });
    }

    /// <summary>A seller with a manager, a company, a lead in the given status and a ready order-form body for it.</summary>
    private async Task<(SalesUserRow person, SalesUserRow manager, string pt, Guid lead, JsonElement options, Func<bool, object> body)> SetUpAsync(string status)
    {
        var manager = await SalesData.CreateAsync(_fx.Db);
        var person = await SalesData.CreateAsync(_fx.Db, "SalesPerson", manager);
        var pt = await TokenAsync(person);
        var options = (await Call(HttpMethod.Get, $"{Api}/leads/options", bearer: pt)).Data;
        var company = (await Call(HttpMethod.Post, $"{Api}/customers", new { name = Unique("Quote Co "), state = "Maharashtra", city = "Pune", contactPerson = "Ms. Riya Patel" }, pt)).Data.GetProperty("id").GetGuid();
        var lead = await Call(HttpMethod.Post, $"{Api}/leads", new
        {
            customerId = company, statusId = StatusId(options, status), typeId = 1, generatedById = person.PublicId, assignedId = person.PublicId,
            leadDate = DateTime.UtcNow.ToString("yyyy-MM-dd")
        }, pt);
        lead.Status.ShouldBe(201, lead.Root.ToString());
        var leadId = lead.Data.GetProperty("id").GetGuid();
        var planId = await PlanIdAsync();
        var of = (await Call(HttpMethod.Get, $"{Api}/order-form/options", bearer: pt)).Data;
        int Default(string list) => of.GetProperty(list).EnumerateArray().Single(o => o.GetProperty("isDefault").GetBoolean()).GetProperty("id").GetInt32();
        object Body(bool asQuotation) => new
        {
            customerId = company, planId, quantity = 1, discountAmount = 0m, startDate = DateTime.UtcNow.ToString("yyyy-MM-dd"), gstPercent = 18m, freeMonths = 0,
            billingFrequencyId = Default("billingFrequencies"), billingMethodId = Default("billingMethods"), paymentMethodId = Default("paymentMethods"),
            paymentTermId = Default("paymentTerms"), currencyId = Default("currencies"),
            primaryContact = new { name = "Ms. Riya Patel" }, billingSameAsPrimary = true, leadId, asQuotation
        };
        return (person, manager, pt, leadId, options, Body);
    }

    [Fact]
    public async Task LeadStatuses_IncludeDemoPocAndProposal_InOrder()
    {
        var pt = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        var o = (await Call(HttpMethod.Get, $"{Api}/leads/options", bearer: pt)).Data;
        o.GetProperty("statuses").EnumerateArray().Select(x => x.GetProperty("name").GetString()).ShouldBe(
            new[] { "Open", "Warm", "Demo", "POC", "Proposal", "Won", "Lost", "Hold", "Disqualified" });
    }

    [Fact]
    public async Task Quotation_WaitsOutsideOrderForms_UntilSigned_AndApproved()
    {
        // Generate Quote is offered on Proposal leads only; a lead in another status picked on the form moves to Proposal.
        var demo = await SetUpAsync("Demo");
        (await Call(HttpMethod.Get, $"{Api}/leads/{demo.lead}", bearer: demo.pt)).Data.GetProperty("canOrder").GetBoolean().ShouldBeFalse();
        var demoQuote = await Call(HttpMethod.Post, $"{Api}/order-form", demo.body(false), demo.pt);
        demoQuote.Status.ShouldBe(201, demoQuote.Root.ToString());
        demoQuote.Data.GetProperty("quoteStatus").GetString().ShouldBe("Pending");
        (await Call(HttpMethod.Get, $"{Api}/leads/{demo.lead}", bearer: demo.pt)).Data.GetProperty("statusCode").GetString().ShouldBe("PROPOSAL");

        var (person, manager, pt, lead, _, body) = await SetUpAsync("Proposal");
        (await Call(HttpMethod.Get, $"{Api}/leads/{lead}", bearer: pt)).Data.GetProperty("canOrder").GetBoolean().ShouldBeTrue();

        var quote = await Call(HttpMethod.Post, $"{Api}/order-form", body(true), pt);
        quote.Status.ShouldBe(201, quote.Root.ToString());
        var id = quote.Data.GetProperty("id").GetGuid();
        var qt = quote.Data.GetProperty("quoteNumber").GetString()!;
        qt.ShouldStartWith("QT-");
        quote.Data.GetProperty("saleNumber").GetString().ShouldBe(qt);
        quote.Data.GetProperty("quoteStatus").GetString().ShouldBe("Pending");

        // Waiting: listed under quotations only; the lead shows it and offers no second quote.
        (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&search={qt}", bearer: pt)).Data.GetProperty("totalCount").GetInt32().ShouldBe(0);
        var quotes = (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&quotes=true&search={qt}", bearer: pt)).Data;
        quotes.GetProperty("totalCount").GetInt32().ShouldBe(1);
        quotes.GetProperty("totalSaleAmount").GetDecimal().ShouldBe(1000m);
        (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&quotes=true&quoteStatus=Approved&search={qt}", bearer: pt)).Data.GetProperty("totalCount").GetInt32().ShouldBe(0);
        var leadNow = (await Call(HttpMethod.Get, $"{Api}/leads/{lead}", bearer: pt)).Data;
        leadNow.GetProperty("canOrder").GetBoolean().ShouldBeFalse();
        leadNow.GetProperty("quoteNumber").GetString().ShouldBe(qt);
        leadNow.GetProperty("quoteStatus").GetString().ShouldBe("Pending");
        (await Call(HttpMethod.Post, $"{Api}/order-form", body(true), pt)).Status.ShouldBe(400);     // one waiting quotation per lead
        // Not an order yet, but its document is tracked; it can still be edited.
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 2 }, pt)).Status.ShouldBe(200);
        var edited = await Call(HttpMethod.Put, $"{Api}/order-form/{id}", body(true), pt);
        edited.Status.ShouldBe(200, edited.Root.ToString());
        edited.Data.GetProperty("saleNumber").GetString().ShouldBe(qt);

        // Comments, then the manager approves it.
        (await Call(HttpMethod.Post, $"{Api}/quotations/{id}/comments", new { comment = "" }, pt)).Status.ShouldBe(400);
        (await Call(HttpMethod.Post, $"{Api}/quotations/{id}/comments", new { comment = "Client asked for 2 more seats" }, pt)).Status.ShouldBe(201);
        var mt = await TokenAsync(manager);
        (await Call(HttpMethod.Put, $"{Api}/quotations/{id}/status", new { status = "Pending" }, mt)).Status.ShouldBe(400);
        // Approved only once the document is Signed.
        (await Call(HttpMethod.Put, $"{Api}/quotations/{id}/status", new { status = "Approved" }, mt)).Status.ShouldBe(400);
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 3 }, pt)).Status.ShouldBe(200);
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}", body(true), pt)).Status.ShouldBe(400);    // the signed form stays as it is
        var approved = await Call(HttpMethod.Put, $"{Api}/quotations/{id}/status", new { status = "Approved", comment = "Price agreed" }, mt);
        approved.Status.ShouldBe(200, approved.Root.ToString());
        var orderNumber = approved.Data.GetProperty("saleNumber").GetString()!;
        orderNumber.ShouldNotStartWith("QT-");
        approved.Data.GetProperty("quoteNumber").GetString().ShouldBe(qt);
        approved.Data.GetProperty("quoteStatus").GetString().ShouldBe("Approved");
        approved.Data.GetProperty("quoteDecidedByName").GetString().ShouldNotBeNullOrWhiteSpace();
        approved.Data.TryGetProperty("quoteDecidedAtUtc", out var at).ShouldBeTrue();
        at.ValueKind.ShouldBe(JsonValueKind.String);
        (await Call(HttpMethod.Put, $"{Api}/quotations/{id}/status", new { status = "Rejected" }, mt)).Status.ShouldBe(400);   // decided once

        // Now an order: in Order forms (found by either number), and the lead is Won with this order.
        (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&search={orderNumber}", bearer: pt)).Data.GetProperty("totalCount").GetInt32().ShouldBe(1);
        (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&search={qt}", bearer: pt)).Data.GetProperty("totalCount").GetInt32().ShouldBe(1);
        var won = (await Call(HttpMethod.Get, $"{Api}/leads/{lead}", bearer: pt)).Data;
        won.GetProperty("statusCode").GetString().ShouldBe("WON");
        won.GetProperty("saleNumber").GetString().ShouldBe(orderNumber);
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 2 }, pt)).Status.ShouldBe(400);   // stays Signed

        // The log: generated, approved (who / when, the order number), and both comments.
        var log = (await Call(HttpMethod.Get, $"{Api}/quotations/{id}/updates", bearer: pt)).Data;
        var items = log.GetProperty("items").EnumerateArray().ToList();
        items.Select(i => i.GetProperty("kind").GetString()).ShouldBe(new[] { "Comment", "Status", "Tracking", "Comment", "Tracking", "Created" });
        // Tracking status changes, with the names (Draft -> Sent to DocuSign -> Signed).
        items[4].GetProperty("oldValue").GetString().ShouldBe("Draft");
        items[4].GetProperty("newValue").GetString().ShouldBe("Sent to DocuSign");
        items[2].GetProperty("newValue").GetString().ShouldBe("Signed");
        var decided = items[1];
        decided.GetProperty("newValue").GetString().ShouldBe("Approved");
        decided.GetProperty("note").GetString().ShouldBe(orderNumber);
        decided.GetProperty("byId").GetGuid().ShouldBe(manager.PublicId);
        (await Call(HttpMethod.Get, $"{Api}/quotations/{id}/updates?kind=Comment", bearer: pt)).Data.GetProperty("totalCount").GetInt32().ShouldBe(2);
        var leadLog = (await Call(HttpMethod.Get, $"{Api}/leads/{lead}/updates", bearer: pt)).Data.GetProperty("items").EnumerateArray().ToList();
        leadLog.ShouldContain(u => u.GetProperty("kind").GetString() == "Quote" && u.GetProperty("field").GetString() == "Approved");
        leadLog.ShouldContain(u => u.GetProperty("kind").GetString() == "Quote" && u.GetProperty("field").GetString() == "Generated");
    }

    [Fact]
    public async Task OldOrderForms_BecomePendingQuotations_AndTheirLeadsGoBackToProposal()
    {
        var (_, _, pt, lead, _, body) = await SetUpAsync("Proposal");
        var id = (await Call(HttpMethod.Post, $"{Api}/order-form", body(true), pt)).Data.GetProperty("id").GetGuid();
        // As an order form saved before quotations (DDL 057 converts those): an S number, no quotation status, Signed, and
        // the lead Won with this order.
        var oldNumber = $"S-1999-{Random.Shared.Next(100000, 999999)}";
        await _fx.Db.ExecuteNonQueryAsync(
            "UPDATE dbo.Sales SET QuoteStatus = NULL, QuoteNumber = NULL, QuoteLeadId = NULL, SaleNumber = @n, TrackingStatusId = 3 WHERE PublicId = @id; " +
            "UPDATE l SET SaleId = s.Id, StatusId = (SELECT Id FROM dbo.LeadStatuses WHERE Code = 'WON') FROM dbo.Leads l JOIN dbo.Sales s ON s.PublicId = @id WHERE l.PublicId = @lead;",
            new[] { TestDb.P("@n", oldNumber), TestDb.P("@id", id), TestDb.P("@lead", lead) });
        (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&search={oldNumber}", bearer: pt)).Data.GetProperty("totalCount").GetInt32().ShouldBe(1);

        await SqlScriptRunner.ApplyFileAsync(_fx.ConnectionString, "DDL/057_Convert_OrderForms_To_Quotations.sql");

        // Now a Pending quotation (out of Order forms), still Signed; the lead is in Proposal with no order.
        var quotes = (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&quotes=true&quoteStatus=Pending", bearer: pt)).Data.GetProperty("items").EnumerateArray().ToList();
        var quote = quotes.Single(s => s.GetProperty("id").GetGuid() == id);
        var qt = quote.GetProperty("saleNumber").GetString()!;
        qt.ShouldStartWith("QT-");
        quote.GetProperty("quoteNumber").GetString().ShouldBe(qt);
        quote.GetProperty("trackingCode").GetString().ShouldBe("SIGNED");
        (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&search={qt}", bearer: pt)).Data.GetProperty("totalCount").GetInt32().ShouldBe(0);
        var leadNow = (await Call(HttpMethod.Get, $"{Api}/leads/{lead}", bearer: pt)).Data;
        leadNow.GetProperty("statusCode").GetString().ShouldBe("PROPOSAL");
        leadNow.GetProperty("quoteNumber").GetString().ShouldBe(qt);
        leadNow.GetProperty("saleNumber").ValueKind.ShouldBe(JsonValueKind.Null);
        var log = (await Call(HttpMethod.Get, $"{Api}/quotations/{id}/updates", bearer: pt)).Data.GetProperty("items").EnumerateArray().ToList();
        log.ShouldContain(u => u.GetProperty("kind").GetString() == "Created" && u.GetProperty("note").GetString() == "Was order " + oldNumber);

        // Approved again: an order with a new number, and the lead is Won.
        var approved = await Call(HttpMethod.Put, $"{Api}/quotations/{id}/status", new { status = "Approved" }, pt);
        approved.Status.ShouldBe(200, approved.Root.ToString());
        approved.Data.GetProperty("saleNumber").GetString().ShouldNotBe(oldNumber);
        (await Call(HttpMethod.Get, $"{Api}/leads/{lead}", bearer: pt)).Data.GetProperty("statusCode").GetString().ShouldBe("WON");
    }

    [Fact]
    public async Task RejectedQuotation_StaysOutOfOrderForms_CannotBeEdited_AndTheLeadCanBeQuotedAgain()
    {
        var (person, _, pt, lead, options, body) = await SetUpAsync("Proposal");
        var id = (await Call(HttpMethod.Post, $"{Api}/order-form", body(true), pt)).Data.GetProperty("id").GetGuid();

        // Only the seller and their manager see or decide it.
        var stranger = await TokenAsync(await SalesData.CreateAsync(_fx.Db));
        (await Call(HttpMethod.Put, $"{Api}/quotations/{id}/status", new { status = "Approved" }, stranger)).Status.ShouldBe(404);
        (await Call(HttpMethod.Get, $"{Api}/quotations/{id}/updates", bearer: stranger)).Status.ShouldBe(404);
        (await Call(HttpMethod.Post, $"{Api}/quotations/{id}/comments", new { comment = "Hi" }, stranger)).Status.ShouldBe(404);

        // Rejected, like approved, only once its document is Signed; then it is not tracked any more.
        (await Call(HttpMethod.Put, $"{Api}/quotations/{id}/status", new { status = "Rejected" }, pt)).Status.ShouldBe(400);
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 3 }, pt)).Status.ShouldBe(200);
        var rejected = await Call(HttpMethod.Put, $"{Api}/quotations/{id}/status", new { status = "Rejected" }, pt);
        rejected.Status.ShouldBe(200, rejected.Root.ToString());
        var qt = rejected.Data.GetProperty("saleNumber").GetString()!;
        qt.ShouldStartWith("QT-");
        (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&search={qt}", bearer: pt)).Data.GetProperty("totalCount").GetInt32().ShouldBe(0);
        (await Call(HttpMethod.Get, $"{Api}/sales?scope=mine&quotes=true&quoteStatus=Rejected&search={qt}", bearer: pt)).Data.GetProperty("totalCount").GetInt32().ShouldBe(1);
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}", body(true), pt)).Status.ShouldBe(400);
        (await Call(HttpMethod.Put, $"{Api}/order-form/{id}/tracking", new { trackingStatusId = 3 }, pt)).Status.ShouldBe(400);

        var leadNow = (await Call(HttpMethod.Get, $"{Api}/leads/{lead}", bearer: pt)).Data;
        leadNow.GetProperty("statusCode").GetString().ShouldBe("PROPOSAL");
        leadNow.GetProperty("canOrder").GetBoolean().ShouldBeTrue();
        // Editable again, but its product stays as it was when the quotation was generated.
        leadNow.GetProperty("canEdit").GetBoolean().ShouldBeTrue();
        object LeadBody(int[] products) => new
        {
            customerId = leadNow.GetProperty("companyId").GetGuid(), statusId = StatusId(options, "Proposal"), typeId = 1,
            generatedById = person.PublicId, assignedId = person.PublicId, leadDate = DateTime.UtcNow.ToString("yyyy-MM-dd"), productIds = products
        };
        var product = options.GetProperty("products")[0].GetProperty("id").GetInt32();
        (await Call(HttpMethod.Put, $"{Api}/leads/{lead}", LeadBody(new[] { product }), pt)).Status.ShouldBe(400);
        var same = await Call(HttpMethod.Put, $"{Api}/leads/{lead}", LeadBody(Array.Empty<int>()), pt);
        same.Status.ShouldBe(200, same.Root.ToString());
        (await Call(HttpMethod.Post, $"{Api}/order-form", body(true), pt)).Status.ShouldBe(201);
    }
}
