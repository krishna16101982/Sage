using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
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
    /// <summary>Add company when the User Panel signs in through i2k2 (AuthSettings:LoginSource = CompanyApi).</summary>
    public partial class CustomerFunctions
    {
        private static IFunctionReturn Invalid(List<string> _errors, string _methodName) => new FunctionReturn
        {
            Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = _errors,
            HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName
        };

        /// <summary>The value with this i2k2 id in the list, or null (an error is added when it is required or not found).</summary>
        private static CompanyApiListItem Pick(IReadOnlyList<CompanyApiListItem> _list, string _id, string _label, bool _required, List<string> _errors)
        {
            string _wanted = _id?.Trim();
            if (string.IsNullOrEmpty(_wanted))
            {
                if (_required) _errors.Add(string.Format(Msg.I2k2ChooseFromList, _label));
                return null;
            }
            CompanyApiListItem _item = _list.FirstOrDefault(i => i.Id == _wanted);
            if (_item == null) _errors.Add(string.Format(Msg.I2k2ChooseFromList, _label));
            return _item;
        }

        /// <summary>The Sage list value (MasterValues.Id) for an i2k2 value: found or added by usp_MasterValue_EnsureI2k2.</summary>
        private async Task<int?> SageListValueAsync(string _masterType, CompanyApiListItem _item, CancellationToken _ct)
        {
            if (_item == null) return null;
            string _name = _item.Name.Trim();
            if (_name.Length > 100) _name = _name[..100];
            return await _databaseFunctions.ExecuteProcedureScalarAsync<int>(SP.MasterValueEnsureI2k2, new[]
            {
                P("@MasterType", _masterType), P("@I2k2Id", _item.Id), P("@Name", _name)
            }, _ct);
        }

        /// <summary>
        /// 1. checks the form and the chosen i2k2 values (state, city, industry, business type, type of customer, by i2k2 id);
        /// 2. refuses a company Sage already has (same GSTIN, or same name in the same city), before i2k2 is asked;
        /// 3. adds it in i2k2 (addCompanyDetails.php) with the person's own i2k2 login;
        /// 4. saves it in Sage with i2k2's company id (Customers.I2k2CompanyId) and the i2k2 values as Sage list values.
        /// If step 4 fails, the company is only in i2k2: the error says its i2k2 company id, and it is logged.
        /// </summary>
        private async Task<(CustomerDto customer, IFunctionReturn functionReturn)> CreateThroughI2k2Async(HttpCustomerPostParams _params, SalesUserContext _user,
            string _ipAddress, string _methodName, CancellationToken _ct)
        {
            #region Local Variables
            CustomerDto _created = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            CompanyApiLogin _login = null;
            IFunctionReturn _noLogin = null;
            string _name = null;
            string _email = null;
            string _phone = null;
            string _gstin = null;
            List<string> _errors = null;
            List<SqlParameter> _details = null;
            Task<IReadOnlyList<CompanyApiListItem>> _states = null;
            Task<IReadOnlyList<CompanyApiListItem>> _industries = null;
            CompanyApiListItem _state = null;
            CompanyApiListItem _city = null;
            CompanyApiListItem _industry = null;
            CompanyApiListItem _businessType = null;
            CompanyApiListItem _customerType = null;
            string _cityName = null;
            string _stateName = null;
            int? _industryId = null;
            int? _businessTypeId = null;
            int? _customerTypeId = null;
            long _i2k2CompanyId = 0;
            Guid _id = default;
            List<SqlParameter> _parameters = null;
            string _why = null;
            bool _isDone = false;
            #endregion

            (_login, _noLogin) = _lookups.LoginOf(_user, _methodName);
            if (_noLogin != null)
            {
                _created = null;
                _functionReturn = _noLogin;
            }
            else
            {
                _name = Clean(_params.Name);
                _email = _params.Email.NullIfWhiteSpace()?.Trim();
                _phone = _params.Phone.NullIfWhiteSpace()?.Trim();
                _gstin = _params.Gstin.NullIfWhiteSpace()?.ToUpperInvariant();

                // The list values come from i2k2 (by id), not from Sage's lists.
                _params.IndustryId = null;
                _params.BusinessTypeId = null;
                _params.CustomerTypeId = null;
                _errors = Validate(_params, _name, _email, _phone, _gstin, out _details);
                if (string.IsNullOrEmpty(Clean(_params.ContactPerson))) _errors.Add("Enter the primary contact's name.");
                if (_email == null) _errors.Add("Enter the primary contact's email.");
                if (_phone == null) _errors.Add("Enter the primary contact's phone.");

                try
                {
                    _states = _lookups.ListAsync(CompanyApiNames.States, _login, null, _ct);
                    _industries = _lookups.ListAsync(CompanyApiNames.Industries, _login, null, _ct);
                    _state = Pick(await _states, _params.I2k2StateId, "state", true, _errors);
                    _city = _state == null ? null
                        : Pick(await _lookups.ListAsync(CompanyApiNames.Cities, _login, _state.Id, _ct), _params.I2k2CityId, "city", true, _errors);
                    _industry = Pick(await _industries, _params.I2k2IndustryId, "industry", true, _errors);
                    _businessType = string.IsNullOrWhiteSpace(_params.I2k2BusinessTypeId) ? null
                        : Pick(await _lookups.ListAsync(CompanyApiNames.BusinessTypes, _login, null, _ct), _params.I2k2BusinessTypeId, "business type", false, _errors);
                    _customerType = string.IsNullOrWhiteSpace(_params.I2k2CustomerTypeId) ? null
                        : Pick(await _lookups.ListAsync(CompanyApiNames.CustomerTypes, _login, null, _ct), _params.I2k2CustomerTypeId, "type of customer", false, _errors);
                }
                catch (CompanyApiException ex)
                {
                    _loggerFunctions.Error(_methodName, "i2k2 lists: " + ex.Message, ex);
                    _created = null;
                    _functionReturn = FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, string.Format(Msg.I2k2Unavailable, ex.Message), "503", _methodName);
                    _isDone = true;
                }

                if (_isDone == false)
                {
                    if (_errors.Count > 0)
                    {
                        _created = null;
                        _functionReturn = Invalid(_errors, _methodName);
                    }
                    else
                    {
                        _cityName = Clean(_city.Name);
                        _stateName = Clean(_state.Name);

                        // Already in Sage? Checked before i2k2 is asked, with the same rules as usp_Customer_Create.
                        if (_gstin != null && await _databaseFunctions.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Customers WHERE GSTIN = @g", new[] { P("@g", _gstin) }, _ct) > 0)
                        {
                            _created = null;
                            _functionReturn = ApplicationCommonFunctions.Conflict("A company with this GSTIN already exists", _methodName);
                        }
                        else if (await _databaseFunctions.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Customers WHERE Name = @n AND ISNULL(City, N'') = ISNULL(@c, N'')",
                                new[] { P("@n", _name), P("@c", _cityName) }, _ct) > 0)
                        {
                            _created = null;
                            _functionReturn = ApplicationCommonFunctions.Conflict("A company with this name already exists in this city. Search for it instead of adding it again", _methodName);
                        }
                        else
                        {
                            // Sage's own list values for the i2k2 ones (the Edit page and reports use Sage's lists).
                            _industryId = await SageListValueAsync("Industry", _industry, _ct);
                            _businessTypeId = await SageListValueAsync("BusinessType", _businessType, _ct);
                            _customerTypeId = await SageListValueAsync("CustomerType", _customerType, _ct);
                            try
                            {
                                _i2k2CompanyId = await _companyApi.CreateCompanyAsync(_login, new CompanyApiNewCompany
                                {
                                    ClientName = Clean(_params.ContactPerson), CompanyName = _name, Email = _email, Phone = _phone,
                                    Address = Clean(_params.Address) ?? string.Empty, Country = Clean(_params.Country) ?? "India",
                                    State = _state, City = _city, Industry = _industry, BusinessType = _businessType, CustomerType = _customerType,
                                    CompanyId = 0 // a new company in i2k2
                                }, _ct);
                            }
                            catch (CompanyApiException ex) when (ex.ResponseCode.HasValue && ex.ResponseCode != 1)
                            {
                                _loggerFunctions.Warning(_methodName, "i2k2 refused the company: " + ex.Message);
                                _created = null;
                                _functionReturn = FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, string.Format(Msg.I2k2Refused, ex.Message), Constants.HttpStatusCodes.BadRequest, _methodName);
                                _isDone = true;
                            }
                            catch (CompanyApiException ex)
                            {
                                _loggerFunctions.Error(_methodName, "i2k2 add company: " + ex.Message, ex);
                                _created = null;
                                _functionReturn = FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, string.Format(Msg.I2k2Unavailable, ex.Message), "503", _methodName);
                                _isDone = true;
                            }

                            if (_isDone == false)
                            {
                                try
                                {
                                    _parameters = new List<SqlParameter>
                                    {
                                        P("@Name", _name), P("@ContactPerson", Clean(_params.ContactPerson)), P("@ContactDesignation", Clean(_params.ContactDesignation)),
                                        P("@Email", _email), P("@Phone", _phone), P("@GSTIN", _gstin),
                                        P("@Address", Clean(_params.Address)), P("@City", _cityName), P("@State", _stateName),
                                        P("@Country", Clean(_params.Country) ?? "India"), P("@SalesUserId", _user.Id), P("@I2k2CompanyId", _i2k2CompanyId)
                                    };
                                    // The extra fields, with the list values found above in place of the (empty) ones from the form.
                                    foreach (SqlParameter _p in _details)
                                    {
                                        if (_p.ParameterName == "@IndustryId") _p.Value = (object)_industryId ?? DBNull.Value;
                                        else if (_p.ParameterName == "@BusinessTypeId") _p.Value = (object)_businessTypeId ?? DBNull.Value;
                                        else if (_p.ParameterName == "@CustomerTypeId") _p.Value = (object)_customerTypeId ?? DBNull.Value;
                                        _parameters.Add(_p);
                                    }
                                    _id = await _databaseFunctions.ExecuteProcedureScalarAsync<Guid>(SP.CustomerCreate, _parameters, _ct);
                                }
                                catch (Exception ex)
                                {
                                    // In i2k2 but not in Sage: say which i2k2 company it is, so it can be linked by hand.
                                    _loggerFunctions.Error(_methodName, $"Added in i2k2 as company {_i2k2CompanyId} but not saved in Sage: {ex.Message}", ex);
                                    _why = ex is AppException ? ex.Message.TrimEnd('.') + "." : "an unexpected error.";
                                    _created = null;
                                    _functionReturn = FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, string.Format(Msg.I2k2SavedOnlyThere, _i2k2CompanyId, _why),
                                        Constants.HttpStatusCodes.Conflict, _methodName);
                                    _isDone = true;
                                }

                                if (_isDone == false)
                                {
                                    _created = await GetRowAsync(_id, _ct);
                                    await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, "Create", "Customer", _id, _user,
                                        new { _created.Name, _created.Gstin, _created.City, I2k2CompanyId = _i2k2CompanyId }, _ipAddress, _ct);
                                    _functionReturn = new FunctionReturn { MethodName = _methodName, HttpStatusCode = Constants.HttpStatusCodes.Created, Message = new List<string> { Msg.CustomerCreatedInI2k2 } };
                                }
                            }
                        }
                    }
                }
            }

            return (_created, _functionReturn);
        }
    }
}
