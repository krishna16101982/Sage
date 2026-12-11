namespace SageCommonLib.CompanyApi
{
    /// <summary>
    /// Bound from the "CompanyApi" configuration section: the i2k2 company API (ApiManagementSystem, document sageapi2.docx)
    /// that Sage searches companies in and adds new companies to. Each API of it has its own token id and token password.
    /// The Endpoints (each API's page, token id and token password) are in their own git-ignored file,
    /// companyapi-endpoints.json (see EndpointsFileName); the shared account's password in appsettings.Local.json. On a
    /// server, environment variables also work (CompanyApi__Password, CompanyApi__Endpoints__Login__TokenPassword, ...).
    /// </summary>
    public class CompanyApiSettings
    {
        public const string SectionName = "CompanyApi";
        /// <summary>The file with the Endpoints, next to appsettings.json (companyapi-endpoints.example.json is its template).</summary>
        public const string EndpointsFileName = "companyapi-endpoints.json";

        /// <summary>e.g. https://sage.i2k2.in/sage/ApiManagementSystem/bidder/WebApplication (each endpoint's Path is added).</summary>
        public string BaseUrl { get; set; } = string.Empty;
        /// <summary>A shared account (Admin, later). Sales users log in with their own i2k2 account instead (User Panel).</summary>
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 30;
        /// <summary>How the request is sent: "Json" (the default: the JSON itself as the body, Content-Type application/json,
        /// as the live server answers) or "Form" (one form field json_request=&lt;json&gt;, as the first document described).</summary>
        public string RequestFormat { get; set; } = CompanyApiRequestFormats.Json;
        /// <summary>How long a login_token is reused before Sage logs in again (the API does not say how long it lasts).</summary>
        public int LoginTokenMinutes { get; set; } = 30;
        /// <summary>
        /// For checking calls by hand (development only, empty = off): a folder where every call is saved as a text file
        /// with its URL, the exact JSON body, a curl line (Insomnia / Postman can import it) and the answer. The files hold
        /// the tokens and the login_token (passwords are masked), so keep the folder out of git (logs/ is ignored).
        /// </summary>
        public string RequestLogFolder { get; set; } = string.Empty;
        /// <summary>One entry per API, by name (see CompanyApiNames): its page and its own token id / token password.</summary>
        public Dictionary<string, CompanyApiEndpoint> Endpoints { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Base URL and the login API's tokens are filled in: a sales user can log in with their own i2k2 account.</summary>
        public bool CanLogIn =>
            !string.IsNullOrWhiteSpace(BaseUrl)
            && Endpoints.TryGetValue(CompanyApiNames.Login, out CompanyApiEndpoint? _login) && _login.IsConfigured;

        /// <summary>CanLogIn, and the shared account (Username / Password) is filled in too.</summary>
        public bool IsConfigured => CanLogIn && !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);
    }

    /// <summary>One API of the company API: its page (e.g. AuthenticationUserLogin.php) and its own tokens.</summary>
    public class CompanyApiEndpoint
    {
        public string Path { get; set; } = string.Empty;
        public string TokenId { get; set; } = string.Empty;
        public string TokenPassword { get; set; } = string.Empty;
        /// <summary>Optional: "Json" or "Form" for this page only, when it differs from CompanyApi:RequestFormat.</summary>
        public string? RequestFormat { get; set; }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(Path) && !string.IsNullOrWhiteSpace(TokenId) && !string.IsNullOrWhiteSpace(TokenPassword);
    }

    /// <summary>CompanyApi:RequestFormat values.</summary>
    public static class CompanyApiRequestFormats
    {
        public const string Json = "Json";
        public const string Form = "Form";
    }

    /// <summary>The names of the APIs under CompanyApi:Endpoints.</summary>
    public static class CompanyApiNames
    {
        public const string Login = "Login";
        public const string States = "States";
        public const string Cities = "Cities";
        public const string Industries = "Industries";
        public const string CompanySearch = "CompanySearch";
        public const string CompanyDetails = "CompanyDetails";
        public const string CompanyCreate = "CompanyCreate";
        /// <summary>getcusomettype.php: the "type of customer" list.</summary>
        public const string CustomerTypes = "CustomerTypes";
        /// <summary>getBusinessType.php: the "business type" list.</summary>
        public const string BusinessTypes = "BusinessTypes";
    }
}
