using System.Collections.Concurrent;
using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace SageCommonLib.CompanyApi
{
    /// <summary>Who Sage is signed in as on the company API (from AuthenticationUserLogin.php). The token is never sent to a browser.</summary>
    public class CompanyApiLogin
    {
        public string UserId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        /// <summary>Sent as "hashkey" to every other API. A new one comes with each login.</summary>
        public string LoginToken { get; set; } = string.Empty;
        public bool IsManager { get; set; }
        public string ManagerId { get; set; } = string.Empty;
        /// <summary>The manager's name and email when the login answer has them (manager_name, manager_email /
        /// manager_email_address); empty when it does not (the answer so far sends only manager_id).</summary>
        public string ManagerName { get; set; } = string.Empty;
        public string ManagerEmail { get; set; } = string.Empty;
        public DateTime LoggedInAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
    }

    /// <summary>The company API refused a call or could not be reached. Message is safe to show (no tokens or passwords).</summary>
    public class CompanyApiException : Exception
    {
        /// <summary>The API's response_code, when it sent one.</summary>
        public int? ResponseCode { get; }
        /// <summary>The HTTP status, when the server answered with an error page (e.g. 404: wrong address).</summary>
        public int? HttpStatus { get; }
        /// <summary>The server answered, but not with JSON (e.g. a PHP error page).</summary>
        public bool IsNotJson { get; init; }

        public CompanyApiException(string _message, int? _responseCode = null, int? _httpStatus = null, Exception? _inner = null)
            : base(_message, _inner)
        {
            ResponseCode = _responseCode;
            HttpStatus = _httpStatus;
        }
    }

    public interface ICompanyApiClient
    {
        /// <summary>The settings are filled in (base URL, username, password, login tokens).</summary>
        bool IsConfigured { get; }
        /// <summary>Base URL and the login API's tokens are filled in, so a person can log in with their own account.</summary>
        bool CanLogIn { get; }
        /// <summary>The shared account's login: reused until it expires, or a new one (_force = true always logs in again).
        /// Throws CompanyApiException when the API refuses or cannot be reached.</summary>
        Task<CompanyApiLogin> LoginAsync(bool _force = false, CancellationToken _ct = default);
        /// <summary>Logs in with a person's own i2k2 account (always a new login, nothing kept here; the password is not stored).
        /// Throws CompanyApiException when the API refuses or cannot be reached.</summary>
        Task<CompanyApiLogin> LoginAsAsync(string _username, string _password, CancellationToken _ct = default);
        /// <summary>
        /// One of the list APIs (States, Cities, Industries, BusinessTypes, CustomerTypes) with the person's login (hashkey +
        /// user_id), plus any extra fields (e.g. the state for Cities). Read generically: the answer's first list other than
        /// ResponseCode; in each item the first "..._id" field is the id and the first "..._name" field is the name.
        /// </summary>
        Task<IReadOnlyList<CompanyApiListItem>> GetListAsync(string _apiName, CompanyApiLogin _login,
            IReadOnlyList<KeyValuePair<string, string>>? _extra = null, CancellationToken _ct = default);
        /// <summary>addCompanyDetails.php: creates the company in i2k2 and returns its company id (last_insert_companyid).</summary>
        Task<long> CreateCompanyAsync(CompanyApiLogin _login, CompanyApiNewCompany _company, CancellationToken _ct = default);
        /// <summary>companyDetails.php (CompanySearch): i2k2's companies whose name matches _search (company id + name),
        /// optionally in one city (its i2k2 city id). No match (i2k2 answers without success) = an empty list.</summary>
        Task<IReadOnlyList<CompanyApiCompanyMatch>> SearchCompaniesAsync(CompanyApiLogin _login, string _search, string? _cityId = null, CancellationToken _ct = default);
        /// <summary>getCompanyListDetails.php (CompanyDetails): one i2k2 company's details, or null when i2k2 has no such company.</summary>
        Task<CompanyApiCompany?> GetCompanyAsync(CompanyApiLogin _login, long _companyId, CancellationToken _ct = default);
    }

    /// <summary>One company found by companyDetails.php: company_id and client_name (which holds the company's name there).</summary>
    public class CompanyApiCompanyMatch
    {
        public long CompanyId { get; set; }
        /// <summary>The company's name (company_name).</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>The contact person (client_name); "" when i2k2 sent none.</summary>
        public string ContactName { get; set; } = string.Empty;
    }

    /// <summary>One company from getCompanyListDetails.php. Text fields are "" when i2k2 sent nothing.</summary>
    public class CompanyApiCompany
    {
        public long CompanyId { get; set; }
        /// <summary>company_names.</summary>
        public string CompanyName { get; set; } = string.Empty;
        /// <summary>client_name: the contact person.</summary>
        public string ContactName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        /// <summary>country_code, when sent (e.g. "+91").</summary>
        public string CountryCode { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
    }

    /// <summary>One value of an i2k2 list (state, city, industry, business type, type of customer).</summary>
    public class CompanyApiListItem
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>What addCompanyDetails.php is sent (names and i2k2 ids of the chosen list values).</summary>
    public class CompanyApiNewCompany
    {
        /// <summary>company_id, sent as a number: 0 for a new company.</summary>
        public long CompanyId { get; set; }
        /// <summary>The contact person (client_name).</summary>
        public string ClientName { get; set; } = string.Empty;
        /// <summary>The company (company_names).</summary>
        public string CompanyName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Country { get; set; } = "India";
        public CompanyApiListItem State { get; set; } = new();
        public CompanyApiListItem City { get; set; } = new();
        public CompanyApiListItem Industry { get; set; } = new();
        public CompanyApiListItem? BusinessType { get; set; }
        public CompanyApiListItem? CustomerType { get; set; }
    }

    /// <summary>
    /// Each Sage sales user's own company API login (token included), kept in this API's memory only: never in the
    /// database and never sent to a browser. Gone when it expires (CompanyApi:LoginTokenMinutes), on log out, or when the
    /// API restarts; the person then logs in again.
    /// </summary>
    public interface ICompanyApiUserLogins
    {
        /// <summary>The person's login, or null when there is none or it has expired.</summary>
        CompanyApiLogin? Get(long _salesUserId);
        void Set(long _salesUserId, CompanyApiLogin _login);
        void Remove(long _salesUserId);
    }

    public class CompanyApiUserLogins : ICompanyApiUserLogins
    {
        private readonly ConcurrentDictionary<long, CompanyApiLogin> _logins = new();
        private readonly TimeProvider _time;

        public CompanyApiUserLogins(TimeProvider? __time = null)
        {
            _time = __time ?? TimeProvider.System;
        }

        public CompanyApiLogin? Get(long _salesUserId)
        {
            if (!_logins.TryGetValue(_salesUserId, out CompanyApiLogin? _login)) return null;
            if (_login.ExpiresAtUtc > _time.GetUtcNow().UtcDateTime) return _login;
            _logins.TryRemove(new KeyValuePair<long, CompanyApiLogin>(_salesUserId, _login));
            return null;
        }

        public void Set(long _salesUserId, CompanyApiLogin _login) => _logins[_salesUserId] = _login;

        public void Remove(long _salesUserId) => _logins.TryRemove(_salesUserId, out _);
    }

    /// <summary>
    /// Calls the i2k2 company API from the server (never from a browser, so its tokens stay here). Every call is a POST of
    /// {"type":"json","tokenid":...,"tokenpassword":..., ...} as a JSON body (or the form field json_request, RequestFormat
    /// = Form): each API has its own token id
    /// and token password (CompanyApi:Endpoints). Login sends username and password and returns user_id and login_token;
    /// the other APIs send them as "user_id" and "hashkey". One instance for the whole API (singleton): the login is kept
    /// and reused for LoginTokenMinutes.
    /// </summary>
    public class CompanyApiClient : ICompanyApiClient
    {
        public const string HttpClientName = "SageCompanyApi";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptionsMonitor<CompanyApiSettings> _settings;
        private readonly TimeProvider _time;
        private readonly SemaphoreSlim _loginLock = new(1, 1);
        private CompanyApiLogin? _login;

        public CompanyApiClient(IHttpClientFactory __httpClientFactory, IOptionsMonitor<CompanyApiSettings> __settings, TimeProvider? __time = null)
        {
            _httpClientFactory = __httpClientFactory;
            _settings = __settings;
            _time = __time ?? TimeProvider.System;
        }

        public bool IsConfigured => _settings.CurrentValue.IsConfigured;

        public async Task<CompanyApiLogin> LoginAsync(bool _force = false, CancellationToken _ct = default)
        {
            CompanyApiLogin? _current = _login;
            if (!_force && _current != null && _current.ExpiresAtUtc > _time.GetUtcNow().UtcDateTime) return _current;

            await _loginLock.WaitAsync(_ct);
            try
            {
                // Someone else may have logged in while this call waited.
                _current = _login;
                if (!_force && _current != null && _current.ExpiresAtUtc > _time.GetUtcNow().UtcDateTime) return _current;

                CompanyApiSettings _s = _settings.CurrentValue;
                if (!_s.IsConfigured) throw new CompanyApiException("The company API is not set up (CompanyApi settings).");
                _login = await LoginCoreAsync(_s, _s.Username, _s.Password, _ct);
                return _login;
            }
            finally
            {
                _loginLock.Release();
            }
        }

        public bool CanLogIn => _settings.CurrentValue.CanLogIn;

        public async Task<CompanyApiLogin> LoginAsAsync(string _username, string _password, CancellationToken _ct = default)
        {
            CompanyApiSettings _s = _settings.CurrentValue;
            if (!_s.CanLogIn) throw new CompanyApiException("The company API is not set up (CompanyApi settings).");
            if (string.IsNullOrWhiteSpace(_username) || string.IsNullOrWhiteSpace(_password))
                throw new CompanyApiException("Enter the company API username and password.");
            return await LoginCoreAsync(_s, _username, _password, _ct);
        }

        public async Task<IReadOnlyList<CompanyApiListItem>> GetListAsync(string _apiName, CompanyApiLogin _login,
            IReadOnlyList<KeyValuePair<string, string>>? _extra = null, CancellationToken _ct = default)
        {
            using JsonDocument _response = await CallAsync(_apiName, _login,
                (_extra ?? Array.Empty<KeyValuePair<string, string>>()).Select(f => new KeyValuePair<string, object?>(f.Key, f.Value)).ToList(), _ct);
            return ReadList(_response.RootElement, _settings.CurrentValue.Endpoints.TryGetValue(_apiName, out CompanyApiEndpoint? _e) ? _e.Path : _apiName);
        }

        /// <summary>
        /// The first list in the answer (any array but ResponseCode), as id + name. The id is the first field ending in "id"
        /// (state_id, city_id, ...), the name the first field with "name" in it, else the first other text field; without
        /// an id field the name is the id too. When the answer has rows but none can be read this way, or no list at all,
        /// it throws with what was there, so the page can show it.
        /// </summary>
        internal static List<CompanyApiListItem> ReadList(JsonElement _root, string _page)
        {
            var _items = new List<CompanyApiListItem>();
            if (_root.ValueKind != JsonValueKind.Object) throw new CompanyApiException($"The company API's {_page} did not answer with a JSON object.");
            JsonProperty? _list = _root.EnumerateObject()
                .Where(p => !p.Name.Equals("ResponseCode", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.Array)
                .Select(p => (JsonProperty?)p).FirstOrDefault();
            if (_list == null)
                throw new CompanyApiException($"The company API's {_page} answered without a list (it sent: {string.Join(", ", _root.EnumerateObject().Select(p => p.Name))}).");

            int _rows = 0;
            var _fieldsSeen = new List<string>();
            foreach (JsonElement _item in _list.Value.Value.EnumerateArray())
            {
                if (_item.ValueKind != JsonValueKind.Object) continue;
                _rows++;
                string _id = string.Empty, _name = string.Empty, _idField = string.Empty, _otherText = string.Empty;
                foreach (JsonProperty _field in _item.EnumerateObject())
                {
                    if (_fieldsSeen.Count < 10 && !_fieldsSeen.Contains(_field.Name)) _fieldsSeen.Add(_field.Name);
                    string _value = Text(_item, _field.Name);
                    if (_value.Length == 0) continue;
                    if (_id.Length == 0 && _field.Name.EndsWith("id", StringComparison.OrdinalIgnoreCase)) { _id = _value; _idField = _field.Name; }
                    else if (_name.Length == 0 && _field.Name.Contains("name", StringComparison.OrdinalIgnoreCase)) _name = _value;
                    else if (_otherText.Length == 0 && _field.Value.ValueKind == JsonValueKind.String) _otherText = _value;
                }
                if (_name.Length == 0) _name = _otherText;
                if (_id.Length == 0) _id = _name;
                if (_name.Length > 0) _items.Add(new CompanyApiListItem { Id = _id, Name = _name });
            }
            if (_rows > 0 && _items.Count == 0)
                throw new CompanyApiException($"The company API's {_page} sent {_rows} row(s) in \"{_list.Value.Name}\" but Sage could not read a name in them (fields: {string.Join(", ", _fieldsSeen)}).");
            return _items;
        }

        public async Task<long> CreateCompanyAsync(CompanyApiLogin _login, CompanyApiNewCompany _c, CancellationToken _ct = default)
        {
            // The document's request fields, in its order, after "company_id" (a number: 0 = a new company).
            // Like city and state, customer_type and business_type carry the chosen value's name ("" when none was chosen).
            var _fields = new List<KeyValuePair<string, object?>>
            {
                new("company_id", _c.CompanyId),
                new("client_name", _c.ClientName), new("company_names", _c.CompanyName), new("email_address", _c.Email),
                new("phonenumber", _c.Phone), new("company_address", _c.Address),
                new("city", _c.City.Name), new("city_id", _c.City.Id), new("state", _c.State.Name), new("state_id", _c.State.Id),
                new("country", _c.Country), new("industry_name", _c.Industry.Name),
                new("customer_type", _c.CustomerType?.Name ?? string.Empty), new("business_type", _c.BusinessType?.Name ?? string.Empty)
            };

            using JsonDocument _response = await CallAsync(CompanyApiNames.CompanyCreate, _login, _fields, _ct);
            JsonElement? _code = FirstOf(_response.RootElement, "ResponseCode");
            string _id = _code.HasValue ? Text(_code.Value, "last_insert_companyid") : string.Empty;
            if (!long.TryParse(_id, out long _companyId) || _companyId <= 0)
                throw new CompanyApiException("The company API said the company was created but sent no company id (last_insert_companyid).");
            return _companyId;
        }

        public async Task<IReadOnlyList<CompanyApiCompanyMatch>> SearchCompaniesAsync(CompanyApiLogin _login, string _search, string? _cityId = null, CancellationToken _ct = default)
        {
            string _text = (_search ?? string.Empty).Trim();
            if (_text.Length == 0) return Array.Empty<CompanyApiCompanyMatch>();
            var _fields = new List<KeyValuePair<string, object?>> { new("city_id", _cityId?.Trim() ?? string.Empty), new("company_search", _text) };
            try
            {
                using JsonDocument _response = await CallAsync(CompanyApiNames.CompanySearch, _login, _fields, _ct);
                return ReadCompanyMatches(_response.RootElement);
            }
            catch (CompanyApiException ex) when (ex.ResponseCode.HasValue && ex.ResponseCode != 1)
            {
                return Array.Empty<CompanyApiCompanyMatch>(); // i2k2 answers "no record" without a success code
            }
        }

        /// <summary>
        /// companyInfoDetails (else the first list): company_id, the company's name (company_name, as i2k2 sends it; else
        /// company_names) and the contact (client_name). Only when no company name is sent is client_name the name.
        /// </summary>
        internal static List<CompanyApiCompanyMatch> ReadCompanyMatches(JsonElement _root)
        {
            var _matches = new List<CompanyApiCompanyMatch>();
            if (_root.ValueKind != JsonValueKind.Object) return _matches;
            JsonElement? _list = _root.TryGetProperty("companyInfoDetails", out JsonElement _named) && _named.ValueKind == JsonValueKind.Array ? _named
                : _root.EnumerateObject().Where(p => !p.Name.Equals("ResponseCode", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.Array)
                       .Select(p => (JsonElement?)p.Value).FirstOrDefault();
            if (_list == null) return _matches;
            foreach (JsonElement _item in _list.Value.EnumerateArray())
            {
                if (!long.TryParse(Text(_item, "company_id"), out long _id) || _id <= 0) continue;
                string _contact = Text(_item, "client_name");
                string _name = FirstText(_item, "company_name", "company_names");
                if (_name.Length == 0) _name = _contact;
                if (_name.Length > 0 && !_matches.Any(m => m.CompanyId == _id))
                    _matches.Add(new CompanyApiCompanyMatch { CompanyId = _id, Name = _name, ContactName = _contact });
            }
            return _matches;
        }

        public async Task<CompanyApiCompany?> GetCompanyAsync(CompanyApiLogin _login, long _companyId, CancellationToken _ct = default)
        {
            if (_companyId <= 0) return null;
            try
            {
                using JsonDocument _response = await CallAsync(CompanyApiNames.CompanyDetails, _login,
                    new List<KeyValuePair<string, object?>> { new("company_id", _companyId.ToString(System.Globalization.CultureInfo.InvariantCulture)) }, _ct);
                return ReadCompany(_response.RootElement, _companyId);
            }
            catch (CompanyApiException ex) when (ex.ResponseCode.HasValue && ex.ResponseCode != 1)
            {
                return null;
            }
        }

        /// <summary>The first row of companyListInfoDetails (as i2k2 sends it; else companyInfoDetails), or null without one.</summary>
        internal static CompanyApiCompany? ReadCompany(JsonElement _root, long _companyId)
        {
            JsonElement? _row = FirstOf(_root, "companyListInfoDetails") ?? FirstOf(_root, "companyInfoDetails");
            if (_row == null) return null;
            JsonElement _c = _row.Value;
            return new CompanyApiCompany
            {
                CompanyId = long.TryParse(Text(_c, "company_id"), out long _id) && _id > 0 ? _id : _companyId,
                CompanyName = FirstText(_c, "company_names", "company_name"),
                ContactName = Text(_c, "client_name"),
                Email = FirstText(_c, "email_address", "email"),
                CountryCode = Text(_c, "country_code"),
                Phone = FirstText(_c, "phonenumber", "phone_number", "phone"),
                Address = FirstText(_c, "company_address", "address"),
                City = FirstText(_c, "city", "city_name"),
                State = FirstText(_c, "state", "state_name"),
                Country = Text(_c, "country")
            };
        }

        /// <summary>The first of the properties that has text, or "".</summary>
        private static string FirstText(JsonElement _item, params string[] _properties)
            => _properties.Select(p => Text(_item, p)).FirstOrDefault(v => v.Length > 0) ?? string.Empty;

        /// <summary>Any API after login: type, its tokenid / tokenpassword, hashkey (login_token), user_id, then the fields.</summary>
        private async Task<JsonDocument> CallAsync(string _apiName, CompanyApiLogin _login, IReadOnlyList<KeyValuePair<string, object?>> _fields, CancellationToken _ct)
        {
            CompanyApiSettings _s = _settings.CurrentValue;
            if (string.IsNullOrWhiteSpace(_s.BaseUrl) || !_s.Endpoints.TryGetValue(_apiName, out CompanyApiEndpoint? _endpoint) || !_endpoint.IsConfigured)
                throw new CompanyApiException($"The company API's {_apiName} API is not set up (CompanyApi:Endpoints:{_apiName}).");
            if (_login == null || string.IsNullOrEmpty(_login.LoginToken))
                throw new CompanyApiException("Not signed in to the company API.");

            using var _buffer = new System.IO.MemoryStream();
            using (var _writer = new Utf8JsonWriter(_buffer, PlainJsonWriter))
            {
                _writer.WriteStartObject();
                _writer.WriteString("type", "json");
                _writer.WriteString("tokenid", _endpoint.TokenId.Trim());
                _writer.WriteString("tokenpassword", _endpoint.TokenPassword.Trim());
                _writer.WriteString("hashkey", _login.LoginToken);
                _writer.WriteString("user_id", _login.UserId);
                foreach (KeyValuePair<string, object?> _field in _fields)
                {
                    // Numbers stay numbers ("company_id": 0); everything else is text, trimmed.
                    if (_field.Value is int _int) _writer.WriteNumber(_field.Key, _int);
                    else if (_field.Value is long _long) _writer.WriteNumber(_field.Key, _long);
                    else _writer.WriteString(_field.Key, (_field.Value as string)?.Trim() ?? _field.Value?.ToString() ?? string.Empty);
                }
                _writer.WriteEndObject();
            }
            string _json = System.Text.Encoding.UTF8.GetString(_buffer.ToArray());

            // Every API is called the same way as the login: the raw JSON body (unless RequestFormat says Form).
            return await SendAsync(_s, _endpoint, _json, FormatFor(_s, _endpoint), _ct);
        }

        /// <summary>
        /// The JSON exactly as typed by hand: "+", "&lt;", "'" and other characters are written as they are, not as + and
        /// the like (the .NET default), because login tokens contain "+" and "/" and i2k2's pages must get them unchanged.
        /// </summary>
        private static readonly JsonWriterOptions PlainJsonWriter = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        private static readonly JsonSerializerOptions PlainJson = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        /// <summary>The page's own RequestFormat, else CompanyApi:RequestFormat (Json by default).</summary>
        private static string FormatFor(CompanyApiSettings _s, CompanyApiEndpoint _endpoint)
            => FormatOf(string.IsNullOrWhiteSpace(_endpoint.RequestFormat) ? _s.RequestFormat : _endpoint.RequestFormat);

        private static string FormatOf(string? _setting)
            => string.Equals(_setting?.Trim(), CompanyApiRequestFormats.Form, StringComparison.OrdinalIgnoreCase) ? CompanyApiRequestFormats.Form : CompanyApiRequestFormats.Json;

        /// <summary>
        /// CompanyApi:RequestLogFolder set: the call as a text file to send again by hand (Insomnia / Postman): URL, headers,
        /// the exact body, a curl line, and the answer. Passwords are masked. Never stops the call when it cannot be written.
        /// </summary>
        private void SaveCall(CompanyApiSettings _s, string _page, string _url, string _format, string _json, string _answer)
        {
            if (string.IsNullOrWhiteSpace(_s.RequestLogFolder)) return;
            try
            {
                string _body = MaskPasswords(_json);
                bool _form = _format == CompanyApiRequestFormats.Form;
                string _sentBody = _form ? "json_request=" + Uri.EscapeDataString(_body) : _body;
                string _contentType = _form ? "application/x-www-form-urlencoded" : "application/json";
                string _nl = Environment.NewLine;
                DateTime _now = _time.GetUtcNow().UtcDateTime;
                string _text =
                    $"Sent {_now:yyyy-MM-dd HH:mm:ss} UTC{_nl}{_nl}" +
                    $"POST {_url}{_nl}Content-Type: {_contentType}{_nl}{_nl}" +
                    $"--- Body (paste as the raw {(_form ? "form" : "JSON")} body) ---{_nl}{_sentBody}{_nl}{_nl}" +
                    $"--- curl (Insomnia / Postman: Import > From curl) ---{_nl}" +
                    $"curl -X POST \"{_url}\" -H \"Content-Type: {_contentType}\" --data-raw '{_sentBody.Replace("'", @"'\''")}'{_nl}{_nl}" +
                    $"--- Answer ---{_nl}{_answer}{_nl}";
                string _folder = System.IO.Path.GetFullPath(_s.RequestLogFolder);
                System.IO.Directory.CreateDirectory(_folder);
                string _name = $"{_now:yyyyMMdd-HHmmss-fff}_{System.IO.Path.GetFileNameWithoutExtension(_page)}_{Guid.NewGuid().ToString("N")[..4]}.txt";
                System.IO.File.WriteAllText(System.IO.Path.Combine(_folder, _name), _text);
            }
            catch (Exception)
            {
                // Only a help for checking by hand: the call itself goes on.
            }
        }

        /// <summary>The JSON with every "password" value replaced, so a saved call never holds a person's password.</summary>
        private static string MaskPasswords(string _json)
        {
            if (!_json.Contains("\"password\"", StringComparison.OrdinalIgnoreCase)) return _json;
            System.Text.Json.Nodes.JsonNode? _node = System.Text.Json.Nodes.JsonNode.Parse(_json);
            if (_node is not System.Text.Json.Nodes.JsonObject _object) return _json;
            foreach (string _key in _object.Select(p => p.Key).Where(k => k.Equals("password", StringComparison.OrdinalIgnoreCase)).ToList())
                _object[_key] = "<your i2k2 password>";
            return _object.ToJsonString(new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        }

        /// <summary>The start of an error page as plain text (tags and extra spaces removed), to show why it failed.</summary>
        private static string Snippet(string? _body)
        {
            if (string.IsNullOrWhiteSpace(_body)) return string.Empty;
            string _text = System.Text.RegularExpressions.Regex.Replace(_body, "<[^>]*>", " ");
            _text = System.Text.RegularExpressions.Regex.Replace(System.Net.WebUtility.HtmlDecode(_text), @"\s+", " ").Trim();
            return _text.Length > 200 ? _text[..200] + "..." : _text;
        }

        /// <summary>One login call (AuthenticationUserLogin.php) with the given account.</summary>
        private async Task<CompanyApiLogin> LoginCoreAsync(CompanyApiSettings _s, string _username, string _password, CancellationToken _ct)
        {
            CompanyApiEndpoint _endpoint = _s.Endpoints[CompanyApiNames.Login];

            // No hashkey at login: the login makes it.
            var _request = new { type = "json", tokenid = _endpoint.TokenId.Trim(), tokenpassword = _endpoint.TokenPassword.Trim(),
                                 username = _username.Trim(), password = _password.Trim() };
            using JsonDocument _response = await SendAsync(_s, _endpoint, JsonSerializer.Serialize(_request, PlainJson), FormatFor(_s, _endpoint), _ct);

            JsonElement _user = FirstOf(_response.RootElement, "userInfoDetails")
                ?? throw new CompanyApiException("The company API login answered without userInfoDetails.");
            string _token = Text(_user, "login_token");
            string _userId = Text(_user, "user_id");
            if (_token.Length == 0 || _userId.Length == 0)
                throw new CompanyApiException("The company API login answered without a login_token or user_id.");

            DateTime _now = _time.GetUtcNow().UtcDateTime;
            return new CompanyApiLogin
            {
                UserId = _userId,
                Name = Text(_user, "name"),
                Email = Text(_user, "email_address"),
                LoginToken = _token,
                IsManager = string.Equals(Text(_user, "is_manager"), "Yes", StringComparison.OrdinalIgnoreCase),
                ManagerId = Text(_user, "manager_id"),
                ManagerName = Text(_user, "manager_name"),
                ManagerEmail = Text(_user, "manager_email") is { Length: > 0 } _managerEmail ? _managerEmail : Text(_user, "manager_email_address"),
                LoggedInAtUtc = _now,
                ExpiresAtUtc = _now.AddMinutes(Math.Max(1, _s.LoginTokenMinutes))
            };
        }

        /// <summary>POSTs the request (JSON body, or json_request form field) and returns the JSON answer when response_code is 1; otherwise throws with the API's message.</summary>
        private async Task<JsonDocument> SendAsync(CompanyApiSettings _s, CompanyApiEndpoint _endpoint, string _json, string _format, CancellationToken _ct)
        {
            string _page = _endpoint.Path.Trim().TrimStart('/');
            string _url = $"{_s.BaseUrl.TrimEnd('/')}/{_page}";
            HttpClient _http = _httpClientFactory.CreateClient(HttpClientName);
            _http.Timeout = TimeSpan.FromSeconds(Math.Max(5, _s.TimeoutSeconds));

            HttpResponseMessage _reply;
            string _body;
            try
            {
                using HttpContent _content = _format == CompanyApiRequestFormats.Form
                    ? new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("json_request", _json) })
                    : new StringContent(_json, System.Text.Encoding.UTF8);
                // "application/json" exactly, as Insomnia sends it (no "; charset=utf-8").
                if (_format != CompanyApiRequestFormats.Form) _content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
                _reply = await _http.PostAsync(_url, _content, _ct);
                _body = await _reply.Content.ReadAsStringAsync(_ct);
            }
            catch (OperationCanceledException) when (!_ct.IsCancellationRequested)
            {
                SaveCall(_s, _page, _url, _format, _json, $"No answer within {_http.Timeout.TotalSeconds:0} seconds.");
                throw new CompanyApiException($"The company API ({_page}) did not answer within {_http.Timeout.TotalSeconds:0} seconds.");
            }
            catch (HttpRequestException ex)
            {
                SaveCall(_s, _page, _url, _format, _json, "Could not be reached: " + ex.Message);
                throw new CompanyApiException($"The company API ({_page}) could not be reached: " + ex.Message, _inner: ex);
            }

            int _status = (int)_reply.StatusCode;
            SaveCall(_s, _page, _url, _format, _json, $"HTTP {_status}{Environment.NewLine}{_body}");
            if (!_reply.IsSuccessStatusCode)
            {
                string _snippet = Snippet(_body);
                throw new CompanyApiException(_status == 404
                    ? $"The company API page was not found (HTTP 404): check CompanyApi:BaseUrl and the {_page} path."
                    : $"The company API's {_page} answered HTTP {_status}{(_snippet.Length > 0 ? ": " + _snippet : ".")}", _httpStatus: _status);
            }

            JsonDocument _doc;
            try
            {
                _doc = JsonDocument.Parse(_body);
            }
            catch (JsonException ex)
            {
                string _snippet = Snippet(_body);
                throw new CompanyApiException($"The company API's {_page} did not answer with JSON{(_snippet.Length > 0 ? ": " + _snippet : ".")}",
                    _httpStatus: _status, _inner: ex) { IsNotJson = true };
            }

            JsonElement? _code = FirstOf(_doc.RootElement, "ResponseCode");
            int? _responseCode = _code.HasValue ? Number(_code.Value, "response_code") : null;
            if (_responseCode != 1)
            {
                string _message = _code.HasValue ? Text(_code.Value, "response_msg") : string.Empty;
                _doc.Dispose();
                throw new CompanyApiException(_message.Length > 0 ? $"The company API refused: {_message}" : "The company API answered without a success code.",
                    _responseCode, _status);
            }
            return _doc;
        }

        /// <summary>The first item of an array property (the API wraps every answer in arrays), or null.</summary>
        internal static JsonElement? FirstOf(JsonElement _root, string _property)
            => _root.ValueKind == JsonValueKind.Object && _root.TryGetProperty(_property, out JsonElement _array)
               && _array.ValueKind == JsonValueKind.Array && _array.GetArrayLength() > 0 ? _array[0] : null;

        /// <summary>A property as text (the API sends numbers as strings, sometimes as numbers); "" when missing.</summary>
        internal static string Text(JsonElement _item, string _property)
        {
            if (_item.ValueKind != JsonValueKind.Object || !_item.TryGetProperty(_property, out JsonElement _value)) return string.Empty;
            return _value.ValueKind switch
            {
                JsonValueKind.String => _value.GetString()?.Trim() ?? string.Empty,
                JsonValueKind.Number => _value.GetRawText(),
                _ => string.Empty
            };
        }

        internal static int? Number(JsonElement _item, string _property)
            => int.TryParse(Text(_item, _property), out int _n) ? _n : null;
    }

    public static class CompanyApiRegistration
    {
        /// <summary>Registers ICompanyApiClient (one per API) and binds the "CompanyApi" settings.</summary>
        public static IServiceCollection AddSageCompanyApi(this IServiceCollection _services, IConfiguration _configuration)
        {
            _services.Configure<CompanyApiSettings>(_configuration.GetSection(CompanyApiSettings.SectionName));
            _services.AddHttpClient(CompanyApiClient.HttpClientName);
            _services.AddSingleton<ICompanyApiClient, CompanyApiClient>();
            _services.AddSingleton<ICompanyApiUserLogins, CompanyApiUserLogins>();
            return _services;
        }

        /// <summary>
        /// Reads companyapi-endpoints.json (next to appsettings.json): each i2k2 API's page, token id and token password,
        /// under "CompanyApi": { "Endpoints": { ... } }. The file is git-ignored and never published (a server keeps its
        /// own copy); companyapi-endpoints.example.json shows its shape. Optional, and environment variables still win.
        /// </summary>
        public static IConfigurationBuilder AddSageCompanyApiEndpoints(this IConfigurationBuilder _config)
            => _config.AddJsonFile(CompanyApiSettings.EndpointsFileName, optional: true, reloadOnChange: true);
    }
}
