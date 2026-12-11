using System;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using SageCommonLib.AppFunctions;
using SageCommonLib.CompanyApi;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.AppValidations;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.AppValidations;
using SageUserApi.Globals;
using SageUserApi.Models;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using Msg = SageUserApi.Globals.ApplicationConstants.Messages;
using SP = SageUserApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageUserApi.AppFunctions
{
    /// <summary>Customers are shared by all sales users: anyone can search them and add new ones.</summary>
    public partial class CustomerFunctions : ICustomerFunctions
    {
        private static readonly string[] SortKeys = { "name", "city", "createdAtUtc" };

        [GeneratedRegex(@"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][0-9A-Z]Z[0-9A-Z]$")]
        private static partial Regex GstinRegex();

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly AuthSettings _authSettings;
        private readonly ICompanyApiClient _companyApi;
        private readonly ICompanyApiLookups _lookups;

        public CustomerFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, IOptions<AuthSettings> __authSettings,
            ICompanyApiClient __companyApi, ICompanyApiLookups __lookups)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            _authSettings = __authSettings.Value;
            _companyApi = __companyApi;
            _lookups = __lookups;
        }

        #region Helpers

        /// <summary>One customer row (dbo.vw_CustomerDetails: GetRowAsync and dbo.usp_Customer_GetPaged).</summary>
        private static CustomerDto MapCustomer(DataRow _row)
        {
            var _customer = new CustomerDto
            {
                Id = _row.GetGuid("PublicId"),
                Name = _row.GetText("Name"),
                ContactPerson = _row.GetText("ContactPerson"),
                ContactDesignation = _row.GetText("ContactDesignation"),
                Email = _row.GetText("Email"),
                Phone = _row.GetText("Phone"),
                Gstin = _row.GetText("GSTIN"),
                Address = _row.GetText("Address"),
                City = _row.GetText("City"),
                State = _row.GetText("State"),
                Country = _row.GetText("Country"),
                CreatedAtUtc = _row.GetUtc("CreatedAtUtc"),
                CreatedByName = _row.GetText("CreatedByName"),
                SaleCount = _row.GetInt("SaleCount")
            };
            CompanyDetails.Map(_row, _customer);
            return _customer;
        }

        /// <summary>One active customer by PublicId, or null.</summary>
        private async Task<CustomerDto> GetRowAsync(Guid _id, CancellationToken _ct)
        {
            StringBuilder _sqlQuery = new StringBuilder();
            _sqlQuery.Append(" SELECT c.* FROM dbo.vw_CustomerDetails c WHERE c.PublicId = @id AND c.IsActive = 1 ");

            (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                _sqlQuery.ToString(), new[] { P("@id", _id) }, "F:Customer:GetRow", _ct);
            EnsureRead(_functionReturn);
            DataRow _row = _dataTable.FirstRow();
            return _row == null ? null : MapCustomer(_row);
        }

        /// <summary>Checks the input; <paramref name="_details"/> gets the extra fields' procedure parameters (CompanyDetails).</summary>
        private static List<string> Validate(HttpCustomerPostParams p, string _name, string _email, string _phone, string _gstin, out List<SqlParameter> _details)
        {
            var _errors = new List<string>();
            if (string.IsNullOrEmpty(_name)) _errors.Add(Msg.CustomerNameRequired);
            else if (_name.Length > 255) _errors.Add(Msg.CustomerNameTooLong);
            if ((p.ContactPerson?.Trim().Length ?? 0) > 50) _errors.Add(Msg.ContactPersonTooLong);
            if ((p.ContactDesignation?.Trim().Length ?? 0) > 100) _errors.Add(Msg.ContactDesignationTooLong);
            if (_email != null && !ValidationFunctions.IsValidEmail(_email)) _errors.Add(Msg.InvalidEmail);
            if (_phone != null && !ValidationFunctions.IsValidPhone(_phone)) _errors.Add(Msg.InvalidPhone);
            if (_gstin != null && !GstinRegex().IsMatch(_gstin)) _errors.Add(Msg.InvalidGstin);
            if ((p.Address?.Trim().Length ?? 0) > 500) _errors.Add(Msg.AddressTooLong);
            if ((p.City?.Trim().Length ?? 0) > 100 || (p.State?.Trim().Length ?? 0) > 100 || (p.Country?.Trim().Length ?? 0) > 100) _errors.Add(Msg.PlaceTooLong);
            _details = CompanyDetails.Prepare(p, Clean(p.Country), _errors);
            return _errors;
        }

        #endregion

        public async Task<(PagedResult<CustomerDto> result, IFunctionReturn functionReturn)> GetCustomersAsync(CustomerFilter _filter, CancellationToken _ct = default)
        {
            string _methodName = "F:Customer:GetCustomers";
            try
            {
                _filter ??= new CustomerFilter();
                PaginationParams _paging = new Pagination().GetPagingParams(_filter, SortKeys, "name");
                if (string.IsNullOrWhiteSpace(_filter.SortDirection)) _paging.SortDirection = "ASC";
                string _search = string.IsNullOrWhiteSpace(_filter.Search) ? null : "%" + _filter.Search.Trim().EscapeLike() + "%";
                var _totalCount = IntOut("@TotalCount");

                (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.CustomerGetPaged, new[]
                {
                    P("@Search", _search), P("@SortBy", _paging.SortBy), P("@SortDirection", _paging.SortDirection),
                    P("@Offset", _paging.Offset), P("@PageSize", _paging.PageSize), _totalCount
                }, _methodName, _ct);
                if (!_functionReturn.Status) return (null, _functionReturn);

                return (new PagedResult<CustomerDto>
                {
                    Items = _dataTable.MapRows(MapCustomer),
                    Page = _paging.Page,
                    PageSize = _paging.PageSize,
                    TotalCount = OutInt(_totalCount)
                }, _functionReturn);
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return (null, ApplicationCommonFunctions.SystemError(_methodName));
            }
        }

        public async Task<(CompanyOptions options, IFunctionReturn functionReturn)> GetOptionsAsync(CancellationToken _ct = default)
        {
            string _methodName = "F:Customer:GetOptions";
            try
            {
                return await CompanyDetails.GetOptionsAsync(_databaseFunctions, _methodName, _ct);
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return (null, ApplicationCommonFunctions.SystemError(_methodName));
            }
        }

        public async Task<(CustomerDto customer, IFunctionReturn functionReturn)> GetCustomerAsync(Guid _id, CancellationToken _ct = default)
        {
            string _methodName = "F:Customer:GetCustomer";
            try
            {
                CustomerDto _customer = await GetRowAsync(_id, _ct);
                return _customer == null
                    ? (null, ApplicationCommonFunctions.NotFound(Msg.CustomerNotFound, _methodName))
                    : (_customer, new FunctionReturn { MethodName = _methodName });
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return (null, ApplicationCommonFunctions.SystemError(_methodName));
            }
        }

        public async Task<(CustomerDto customer, IFunctionReturn functionReturn)> UpdateCustomerAsync(Guid _id, HttpCustomerPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default)
        {
            string _methodName = "F:Customer:UpdateCustomer";
            try
            {
                _params ??= new HttpCustomerPostParams();
                // The name cannot change: it is checked against the saved one, never taken from the request.
                CustomerDto _before = await GetRowAsync(_id, _ct);
                if (_before == null) return (null, ApplicationCommonFunctions.NotFound(Msg.CustomerNotFound, _methodName));
                if (!string.IsNullOrWhiteSpace(_params.Name) && Clean(_params.Name) != _before.Name)
                    return (null, ApplicationCommonFunctions.BadRequest("The company name cannot be changed.", _methodName));

                string _email = _params.Email.NullIfWhiteSpace();
                string _phone = _params.Phone.NullIfWhiteSpace();
                string _gstin = _params.Gstin.NullIfWhiteSpace()?.ToUpperInvariant();
                List<string> _errors = Validate(_params, _before.Name, _email, _phone, _gstin, out List<SqlParameter> _details);
                if (_errors.Count > 0)
                    return (null, new FunctionReturn { Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = _errors, HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName });

                try
                {
                    var _parameters = new List<SqlParameter>
                    {
                        P("@PublicId", _id), P("@ContactPerson", Clean(_params.ContactPerson)), P("@ContactDesignation", Clean(_params.ContactDesignation)),
                        P("@Email", _email), P("@Phone", _phone), P("@GSTIN", _gstin),
                        P("@Address", Clean(_params.Address)), P("@City", Clean(_params.City)), P("@State", Clean(_params.State)),
                        P("@Country", Clean(_params.Country) ?? "India"), P("@SalesUserId", _user.Id)
                    };
                    _parameters.AddRange(_details);
                    await _databaseFunctions.ExecuteProcedureScalarAsync<Guid>(SP.CustomerUpdateDetails, _parameters, _ct);
                }
                catch (AppException ex)
                {
                    return (null, FunctionReturn.Fail(ex.MessageType, ex.Message, ex.HttpStatusCode, _methodName));
                }

                CustomerDto _after = await GetRowAsync(_id, _ct);
                await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, "Update", "Customer", _id, _user, new
                {
                    _after.Name,
                    Before = new { _before.ContactPerson, _before.ContactDesignation, _before.Email, _before.Phone, _before.Gstin, _before.Address, _before.City, _before.State, _before.Country, Details = CompanyDetails.Snapshot(_before) },
                    After = new { _after.ContactPerson, _after.ContactDesignation, _after.Email, _after.Phone, _after.Gstin, _after.Address, _after.City, _after.State, _after.Country, Details = CompanyDetails.Snapshot(_after) }
                }, _ipAddress, _ct);
                return (_after, new FunctionReturn { MethodName = _methodName, Message = new List<string> { "Company saved." } });
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return (null, ApplicationCommonFunctions.SystemError(_methodName));
            }
        }

        public async Task<(CustomerDto customer, IFunctionReturn functionReturn)> CreateCustomerAsync(HttpCustomerPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default)
        {
            string _methodName = "F:Customer:CreateCustomer";
            try
            {
                _params ??= new HttpCustomerPostParams();
                // Signed in through i2k2: the company is created in i2k2 first, then here with i2k2's company id.
                if (_authSettings.UsesCompanyApi) return await CreateThroughI2k2Async(_params, _user, _ipAddress, _methodName, _ct);
                string _name = Clean(_params.Name);
                string _email = _params.Email.NullIfWhiteSpace();
                string _phone = _params.Phone.NullIfWhiteSpace();
                string _gstin = _params.Gstin.NullIfWhiteSpace()?.ToUpperInvariant();

                List<string> _errors = Validate(_params, _name, _email, _phone, _gstin, out List<SqlParameter> _details);
                if (_errors.Count > 0)
                    return (null, new FunctionReturn { Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = _errors, HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName });

                Guid _id;
                try
                {
                    // The procedure refuses duplicates (same GSTIN, or same name in the same city) under one lock.
                    var _parameters = new List<SqlParameter>
                    {
                        P("@Name", _name), P("@ContactPerson", Clean(_params.ContactPerson)), P("@ContactDesignation", Clean(_params.ContactDesignation)),
                        P("@Email", _email), P("@Phone", _phone), P("@GSTIN", _gstin),
                        P("@Address", Clean(_params.Address)), P("@City", Clean(_params.City)), P("@State", Clean(_params.State)),
                        P("@Country", Clean(_params.Country) ?? "India"), P("@SalesUserId", _user.Id)
                    };
                    _parameters.AddRange(_details);
                    _id = await _databaseFunctions.ExecuteProcedureScalarAsync<Guid>(SP.CustomerCreate, _parameters, _ct);
                }
                catch (AppException ex)
                {
                    return (null, FunctionReturn.Fail(ex.MessageType, ex.Message, ex.HttpStatusCode, _methodName));
                }

                CustomerDto _created = await GetRowAsync(_id, _ct);
                await SalesAudit.LogAsync(_databaseFunctions, _loggerFunctions, "Create", "Customer", _id, _user,
                    new { _created.Name, _created.Gstin, _created.City }, _ipAddress, _ct);
                return (_created, new FunctionReturn { MethodName = _methodName, HttpStatusCode = Constants.HttpStatusCodes.Created, Message = new List<string> { Msg.CustomerCreated } });
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return (null, ApplicationCommonFunctions.SystemError(_methodName));
            }
        }
    }
}
