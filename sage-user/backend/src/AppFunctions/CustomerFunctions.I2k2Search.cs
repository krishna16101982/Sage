using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppValidations;
using SageCommonLib.CompanyApi;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppValidations;
using SageUserApi.Models;
using SageUserApi.Models.HttpPost;
using Msg = SageUserApi.Globals.ApplicationConstants.Messages;
using SP = SageUserApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageUserApi.AppFunctions
{
    /// <summary>
    /// Finding a company in i2k2 instead of Sage's own list (sign-in through i2k2): the lead page and the order form search
    /// i2k2 (companyDetails.php), read one company's details (getCompanyListDetails.php), and use it. A lead or an order
    /// needs a Sage company, so using an i2k2 company finds the Sage company with that i2k2 company id, links the Sage
    /// company of the same name and city that has none yet, or adds it to Sage from i2k2's details. It is never added to
    /// i2k2 again (it is already there).
    /// </summary>
    public partial class CustomerFunctions
    {
        private const int MaxI2k2Search = 100;
        /// <summary>i2k2 refuses shorter text ("Company name must be at least 3 digit").</summary>
        private const int MinI2k2Search = 3;

        /// <summary>Sage companies already linked to these i2k2 companies: i2k2 company id → Sage PublicId.</summary>
        private async Task<Dictionary<long, Guid>> SageIdsOfAsync(IReadOnlyCollection<long> _i2k2Ids, CancellationToken _ct)
        {
            var _found = new Dictionary<long, Guid>();
            if (_i2k2Ids.Count == 0) return _found;
            // The ids are numbers from i2k2's answer, passed as one comma-separated parameter (never put into the SQL).
            (IFunctionReturn _read, DataTable _table) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                " SELECT c.I2k2CompanyId, c.PublicId FROM dbo.Customers c " +
                " JOIN STRING_SPLIT(@ids, ',') s ON TRY_CAST(s.value AS BIGINT) = c.I2k2CompanyId ",
                new[] { P("@ids", string.Join(",", _i2k2Ids.Distinct())) }, "F:Customer:SageIdsOf", _ct);
            if (!_read.Status) return _found;
            foreach (DataRow _row in _table.Rows) _found[_row.GetLong("I2k2CompanyId")] = _row.GetGuid("PublicId");
            return _found;
        }

        private IFunctionReturn NotI2k2(string _methodName)
            => FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, Msg.I2k2SearchOff, Constants.HttpStatusCodes.BadRequest, _methodName);

        public async Task<(List<I2k2CompanyMatch> companies, IFunctionReturn functionReturn)> SearchI2k2Async(string _search, string _cityId, SalesUserContext _user, CancellationToken _ct = default)
        {
            string _methodName = "F:Customer:SearchI2k2";
            try
            {
                if (!_authSettings.UsesCompanyApi) return (null, NotI2k2(_methodName));
                string _text = (_search ?? string.Empty).Trim();
                if (_text.Length > MaxI2k2Search) _text = _text[..MaxI2k2Search];
                if (_text.Length < MinI2k2Search) return (new List<I2k2CompanyMatch>(), new FunctionReturn { MethodName = _methodName });
                string _city = string.IsNullOrWhiteSpace(_cityId) || _cityId.Trim().Length > 20 ? null : _cityId.Trim();

                (CompanyApiLogin _login, IFunctionReturn _noLogin) = _lookups.LoginOf(_user, _methodName);
                if (_noLogin != null) return (null, _noLogin);
                IReadOnlyList<CompanyApiCompanyMatch> _matches;
                try
                {
                    _matches = await _companyApi.SearchCompaniesAsync(_login, _text, _city, _ct);
                }
                catch (CompanyApiException ex)
                {
                    _loggerFunctions.Error(_methodName, "i2k2 company search: " + ex.Message, ex);
                    return (null, FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, string.Format(Msg.I2k2Unavailable, ex.Message), "503", _methodName));
                }

                Dictionary<long, Guid> _inSage = await SageIdsOfAsync(_matches.Select(m => m.CompanyId).ToList(), _ct);
                return (_matches.Select(m => new I2k2CompanyMatch
                {
                    I2k2CompanyId = m.CompanyId,
                    Name = m.Name,
                    ContactName = string.IsNullOrWhiteSpace(m.ContactName) ? null : m.ContactName,
                    SageId = _inSage.TryGetValue(m.CompanyId, out Guid _id) ? _id : null
                }).ToList(), new FunctionReturn { MethodName = _methodName });
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return (null, ApplicationCommonFunctions.SystemError(_methodName));
            }
        }

        /// <summary>One i2k2 company's details, or NotFound / a failure.</summary>
        private async Task<(CompanyApiCompany company, IFunctionReturn failure)> ReadI2k2CompanyAsync(long _i2k2CompanyId, SalesUserContext _user, string _methodName, CancellationToken _ct)
        {
            if (!_authSettings.UsesCompanyApi) return (null, NotI2k2(_methodName));
            if (_i2k2CompanyId <= 0) return (null, ApplicationCommonFunctions.NotFound(Msg.I2k2CompanyNotFound, _methodName));
            (CompanyApiLogin _login, IFunctionReturn _noLogin) = _lookups.LoginOf(_user, _methodName);
            if (_noLogin != null) return (null, _noLogin);
            try
            {
                CompanyApiCompany _company = await _companyApi.GetCompanyAsync(_login, _i2k2CompanyId, _ct);
                return _company == null ? (null, ApplicationCommonFunctions.NotFound(Msg.I2k2CompanyNotFound, _methodName)) : (_company, null);
            }
            catch (CompanyApiException ex)
            {
                _loggerFunctions.Error(_methodName, "i2k2 company details: " + ex.Message, ex);
                return (null, FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, string.Format(Msg.I2k2Unavailable, ex.Message), "503", _methodName));
            }
        }

        /// <summary>An i2k2 phone as Sage keeps it (10 digits, a leading 0 / 91 dropped), or null when it is not a phone number.</summary>
        private static string PhoneOf(string _phone)
        {
            string _digits = Regex.Replace(_phone ?? string.Empty, "[^0-9]", "");
            if (_digits.Length == 11 && _digits.StartsWith('0')) _digits = _digits[1..];
            if (_digits.Length == 12 && _digits.StartsWith("91")) _digits = _digits[2..];
            return ValidationFunctions.IsValidPhone(_digits) ? _digits : null;
        }

        private static string Cut(string _value, int _max)
        {
            string _clean = Clean(_value);
            return _clean == null ? null : _clean.Length > _max ? _clean[.._max] : _clean;
        }

        public async Task<(I2k2CompanyDetails company, IFunctionReturn functionReturn)> GetI2k2CompanyAsync(long _i2k2CompanyId, SalesUserContext _user, CancellationToken _ct = default)
        {
            string _methodName = "F:Customer:GetI2k2Company";
            try
            {
                if (!_authSettings.UsesCompanyApi) return (null, NotI2k2(_methodName));
                // Already in Sage: the details saved there (with the last lead), not i2k2's.
                Dictionary<long, Guid> _inSage = await SageIdsOfAsync(new[] { _i2k2CompanyId }, _ct);
                if (_inSage.TryGetValue(_i2k2CompanyId, out Guid _sageId))
                {
                    CustomerDto _s = await GetRowAsync(_sageId, _ct);
                    return (new I2k2CompanyDetails
                    {
                        I2k2CompanyId = _i2k2CompanyId, CompanyName = _s.Name, ContactName = _s.ContactPerson, Email = _s.Email, Phone = _s.Phone,
                        Address = _s.Address, City = _s.City, State = _s.State, Country = _s.Country, SageId = _sageId, FromSage = true
                    }, new FunctionReturn { MethodName = _methodName });
                }

                (CompanyApiCompany _c, IFunctionReturn _failure) = await ReadI2k2CompanyAsync(_i2k2CompanyId, _user, _methodName, _ct);
                if (_failure != null) return (null, _failure);
                string _email = _c.Email.NullIfWhiteSpace()?.Trim();
                return (new I2k2CompanyDetails
                {
                    I2k2CompanyId = _i2k2CompanyId,
                    CompanyName = Clean(_c.CompanyName),
                    ContactName = Clean(_c.ContactName),
                    Email = _email != null && ValidationFunctions.IsValidEmail(_email) ? _email : null,
                    Phone = PhoneOf(_c.Phone),
                    Address = Clean(_c.Address),
                    City = Clean(_c.City),
                    State = Clean(_c.State),
                    Country = Clean(_c.Country)
                }, new FunctionReturn { MethodName = _methodName });
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return (null, ApplicationCommonFunctions.SystemError(_methodName));
            }
        }

        /// <summary>
        /// The details entered on the lead form, checked and made ready to save (empty = keep what is saved). Null when
        /// none were sent (the order form). Errors are added for an invalid email or phone.
        /// </summary>
        private static CompanyApiCompany EnteredDetails(HttpI2k2CompanyPostParams _params, List<string> _errors)
        {
            if (_params == null || new[] { _params.Name, _params.ContactPerson, _params.Email, _params.Phone, _params.Address, _params.City, _params.State, _params.Country }
                    .All(string.IsNullOrWhiteSpace)) return null;
            string _email = _params.Email.NullIfWhiteSpace()?.Trim();
            if (_email != null && (_email.Length > 256 || !ValidationFunctions.IsValidEmail(_email))) _errors.Add(Msg.InvalidEmail);
            string _phone = null;
            if (!string.IsNullOrWhiteSpace(_params.Phone))
            {
                _phone = PhoneOf(_params.Phone);
                if (_phone == null) _errors.Add(Msg.InvalidPhone);
            }
            return new CompanyApiCompany
            {
                CompanyName = Cut(_params.Name, 255) ?? string.Empty, ContactName = Cut(_params.ContactPerson, 150) ?? string.Empty,
                Email = _email ?? string.Empty, Phone = _phone ?? string.Empty, Address = Cut(_params.Address, 500) ?? string.Empty,
                City = Cut(_params.City, 100) ?? string.Empty, State = Cut(_params.State, 100) ?? string.Empty,
                Country = Cut(_params.Country, 100) ?? string.Empty
            };
        }

        /// <summary>
        /// Saves the entered details on the Sage company of this i2k2 company (usp_Customer_SaveI2k2Details): the old
        /// details go to dbo.CustomerDetailHistory first, only when something changed. Null when saved, else the failure.
        /// </summary>
        private async Task<IFunctionReturn> SaveEnteredDetailsAsync(long _i2k2CompanyId, CompanyApiCompany _entered, SalesUserContext _user, string _ipAddress, string _methodName, CancellationToken _ct)
        {
            static object Value(string _v) => string.IsNullOrWhiteSpace(_v) ? DBNull.Value : _v;
            (IFunctionReturn _saved, DataTable _table) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.CustomerSaveI2k2Details, new[]
            {
                P("@I2k2CompanyId", _i2k2CompanyId), P("@Name", Value(_entered.CompanyName)), P("@ContactPerson", Value(_entered.ContactName)),
                P("@Email", Value(_entered.Email)), P("@Phone", Value(_entered.Phone)), P("@Address", Value(_entered.Address)),
                P("@City", Value(_entered.City)), P("@State", Value(_entered.State)), P("@Country", Value(_entered.Country)),
                P("@Source", "Lead"), P("@SalesUserId", _user.Id)
            }, _methodName, _ct);
            if (!_saved.Status) return _saved;
            if (_table.Rows.Count > 0 && _table.Rows[0].GetBool("Changed"))
                await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, "UpdateFromLead", "Customer", _table.Rows[0].GetGuid("PublicId"), _user,
                    new { Name = _entered.CompanyName, _entered.City, I2k2CompanyId = _i2k2CompanyId }, _ipAddress, _ct);
            return null;
        }

        /// <summary>An entered value, else i2k2's.</summary>
        private static string Either(string _entered, string _i2k2) => string.IsNullOrWhiteSpace(_entered) ? _i2k2 : _entered;

        public async Task<(CustomerDto customer, IFunctionReturn functionReturn)> UseI2k2CompanyAsync(long _i2k2CompanyId, HttpI2k2CompanyPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default)
        {
            string _methodName = "F:Customer:UseI2k2Company";
            try
            {
                if (!_authSettings.UsesCompanyApi) return (null, NotI2k2(_methodName));
                var _errors = new List<string>();
                CompanyApiCompany _entered = EnteredDetails(_params, _errors);
                if (_errors.Count > 0) return (null, Invalid(_errors, _methodName));

                // 1. Already in Sage (one Sage company per i2k2 company id): the lead form's details are saved on it.
                Dictionary<long, Guid> _inSage = await SageIdsOfAsync(new[] { _i2k2CompanyId }, _ct);
                if (_inSage.TryGetValue(_i2k2CompanyId, out Guid _existing))
                {
                    if (_entered != null)
                    {
                        IFunctionReturn _notSaved = await SaveEnteredDetailsAsync(_i2k2CompanyId, _entered, _user, _ipAddress, _methodName, _ct);
                        if (_notSaved != null) return (null, _notSaved);
                    }
                    return (await GetRowAsync(_existing, _ct), new FunctionReturn { MethodName = _methodName });
                }

                (CompanyApiCompany _c, IFunctionReturn _failure) = await ReadI2k2CompanyAsync(_i2k2CompanyId, _user, _methodName, _ct);
                if (_failure != null) return (null, _failure);
                // What is saved: the lead form's details, else i2k2's.
                string _name = Cut(Either(_entered?.CompanyName, _c.CompanyName), 255);
                if (_name == null) return (null, FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, Msg.I2k2CompanyNoName, Constants.HttpStatusCodes.BadRequest, _methodName));
                string _city = Cut(Either(_entered?.City, _c.City), 100);

                // 2. The same company added in Sage before it came from i2k2 (same name and city, no i2k2 id): linked to it.
                Guid? _linked = await _databaseFunctions.ExecuteScalarAsync<Guid?>(
                    " UPDATE dbo.Customers SET I2k2CompanyId = @i2k2 OUTPUT inserted.PublicId " +
                    " WHERE Id = (SELECT TOP 1 Id FROM dbo.Customers WHERE Name = @n AND ISNULL(City, N'') = ISNULL(@c, N'') AND I2k2CompanyId IS NULL ORDER BY Id) ",
                    new[] { P("@i2k2", _i2k2CompanyId), P("@n", _name), P("@c", _city) }, _ct);
                if (_linked.HasValue && _linked.Value != Guid.Empty)
                {
                    await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, "LinkI2k2", "Customer", _linked.Value, _user,
                        new { Name = _name, City = _city, I2k2CompanyId = _i2k2CompanyId }, _ipAddress, _ct);
                    if (_entered != null)
                    {
                        IFunctionReturn _notSaved = await SaveEnteredDetailsAsync(_i2k2CompanyId, _entered, _user, _ipAddress, _methodName, _ct);
                        if (_notSaved != null) return (null, _notSaved);
                    }
                    return (await GetRowAsync(_linked.Value, _ct), new FunctionReturn { MethodName = _methodName });
                }

                // 3. Added to Sage with its i2k2 company id, from the lead form's details, else i2k2's.
                string _email = Either(_entered?.Email, _c.Email.NullIfWhiteSpace()?.Trim());
                if (_email != null && (!ValidationFunctions.IsValidEmail(_email) || _email.Length > 256)) _email = null;
                Guid _id;
                try
                {
                    _id = await _databaseFunctions.ExecuteProcedureScalarAsync<Guid>(SP.CustomerCreate, new[]
                    {
                        P("@Name", _name), P("@ContactPerson", Cut(Either(_entered?.ContactName, _c.ContactName), 150)), P("@Email", _email),
                        P("@Phone", Either(_entered?.Phone, PhoneOf(_c.Phone))),
                        P("@Address", Cut(Either(_entered?.Address, _c.Address), 500)), P("@City", _city), P("@State", Cut(Either(_entered?.State, _c.State), 100)),
                        P("@Country", Cut(Either(_entered?.Country, _c.Country), 100) ?? "India"), P("@SalesUserId", _user.Id), P("@I2k2CompanyId", _i2k2CompanyId)
                    }, _ct);
                }
                catch (AppException ex)
                {
                    // Someone used it at the same moment, or a Sage company of that name and city is linked to another i2k2 company.
                    Dictionary<long, Guid> _now = await SageIdsOfAsync(new[] { _i2k2CompanyId }, _ct);
                    if (_now.TryGetValue(_i2k2CompanyId, out Guid _raced)) return (await GetRowAsync(_raced, _ct), new FunctionReturn { MethodName = _methodName });
                    return (null, ApplicationCommonFunctions.Conflict(ex.Message, _methodName));
                }

                CustomerDto _created = await GetRowAsync(_id, _ct);
                await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, "CreateFromI2k2", "Customer", _id, _user,
                    new { _created.Name, _created.City, I2k2CompanyId = _i2k2CompanyId }, _ipAddress, _ct);
                return (_created, new FunctionReturn { MethodName = _methodName, HttpStatusCode = Constants.HttpStatusCodes.Created });
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return (null, ApplicationCommonFunctions.SystemError(_methodName));
            }
        }
    }
}
