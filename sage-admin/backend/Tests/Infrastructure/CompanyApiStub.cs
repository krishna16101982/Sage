using System.Net;
using System.Text;

namespace SageAdminApi.Tests.Infrastructure;

/// <summary>
/// Stands in for the i2k2 company API in tests: answers every request with Reply (a login success by default) and keeps
/// the JSON each one sent (the body, or the form field json_request with RequestFormat = Form). The real server is never called.
/// </summary>
public sealed class CompanyApiStub : HttpMessageHandler
{
    public const string LoginSuccess =
        "{\"ResponseCode\":[{\"response_code\":1,\"response_msg\":\"Success\"}],\"userInfoDetails\":[{\"user_id\":\"374\",\"name\":\"testapi2\"," +
        "\"email_address\":\"sage@company-api.test\",\"login_token\":\"stub-token\",\"is_manager\":\"No\",\"manager_id\":\"0\"}]}";

    public Func<HttpRequestMessage, (HttpStatusCode status, string body)> Reply { get; set; } = _ => (HttpStatusCode.OK, LoginSuccess);
    public List<(Uri? url, string json)> Requests { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string form = request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        string json = form.StartsWith("json_request=") ? WebUtility.UrlDecode(form["json_request=".Length..]) : form;
        lock (Requests) Requests.Add((request.RequestUri, json));
        var (status, body) = Reply(request);
        return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }

    /// <summary>Shared by every HttpClient the factory makes: never disposed with them.</summary>
    protected override void Dispose(bool disposing) { }
}
