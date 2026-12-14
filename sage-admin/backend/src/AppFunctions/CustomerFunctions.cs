using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using SageAdminApi.AppFunctions.Interfaces;
using SageAdminApi.AppValidations;
using SageAdminApi.Globals;
using SageAdminApi.Models;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.AppValidations;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SP = SageAdminApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageAdminApi.AppFunctions
{
    /// <summary>
    /// Customers from the Admin Panel: list, add and edit. The table is shared with the User Panel (sales users add
    /// customers there too); the same duplicate rules apply (same GSTIN, or same name in the same city).
    /// </summary>
    public partial class CustomerFunctions : ICustomerFunctions
    {
        private static readonly string[] SortKeys = { "name", "city", "createdAtUtc" };

        internal static class Messages
        {
            public const string NameRequired = "Company name is required (up to 255 characters).";
            public const string ContactPersonTooLong = "Contact name must be 50 characters or fewer.";
            public const string ContactDesignationTooLong = "Designation must be 100 characters or fewer.";
            public const string InvalidEmail = "Enter a valid email address.";
            public const string InvalidPhone = "Enter a 10-digit phone number (digits only, +91 optional).";
            public const string InvalidGstin = "Enter a valid 15-character GSTIN (e.g. 27AAPFU0939F1ZV).";
            public const string AddressTooLong = "Address must be 500 characters or fewer.";
            public const string PlaceTooLong = "City, state and country must be 100 characters or fewer.";
            public const string NotFound = "Company not found.";
        }

        [GeneratedRegex(@"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][0-9A-Z]Z[0-9A-Z]$")]
        private static partial Regex GstinRegex();

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly IAuditFunctions _auditFunctions;

        public CustomerFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, IAuditFunctions __auditFunctions)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            _auditFunctions = __auditFunctions;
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

        private static object Snapshot(CustomerDto c) => c == null ? null : new { c.Name, c.ContactPerson, c.ContactDesignation, c.Email, c.Phone, c.Gstin, c.Address, c.City, c.State, c.Country, Details = CompanyDetails.Snapshot(c) };

        /// <summary>Validates and normalises the input; returns the procedure parameters (without the actor) or the errors.</summary>
        private static (List<SqlParameter> parameters, List<string> errors) Prepare(HttpCustomerPostParams p)
        {
            p ??= new HttpCustomerPostParams();
            string _name = Clean(p.Name);
            string _email = p.Email.NullIfWhiteSpace();
            string _phone = p.Phone.NullIfWhiteSpace();
            string _gstin = p.Gstin.NullIfWhiteSpace()?.ToUpperInvariant();

            var _errors = new List<string>();
            if (string.IsNullOrEmpty(_name) || _name.Length > 255) _errors.Add(Messages.NameRequired);
            if ((p.ContactPerson?.Trim().Length ?? 0) > 50) _errors.Add(Messages.ContactPersonTooLong);
            if ((p.ContactDesignation?.Trim().Length ?? 0) > 100) _errors.Add(Messages.ContactDesignationTooLong);
            if (_email != null && !ValidationFunctions.IsValidEmail(_email)) _errors.Add(Messages.InvalidEmail);
            if (_phone != null && !ValidationFunctions.IsValidPhone(_phone)) _errors.Add(Messages.InvalidPhone);
            if (_gstin != null && !GstinRegex().IsMatch(_gstin)) _errors.Add(Messages.InvalidGstin);
            if ((p.Address?.Trim().Length ?? 0) > 500) _errors.Add(Messages.AddressTooLong);
            if ((p.City?.Trim().Length ?? 0) > 100 || (p.State?.Trim().Length ?? 0) > 100 || (p.Country?.Trim().Length ?? 0) > 100) _errors.Add(Messages.PlaceTooLong);

            var _parameters = new List<SqlParameter>
            {
                P("@Name", _name), P("@ContactPerson", Clean(p.ContactPerson)), P("@ContactDesignation", Clean(p.ContactDesignation)), P("@Email", _email), P("@Phone", _phone), P("@GSTIN", _gstin),
                P("@Address", Clean(p.Address)), P("@City", Clean(p.City)), P("@State", Clean(p.State)), P("@Country", Clean(p.Country) ?? "India")
            };
            _parameters.AddRange(CompanyDetails.Prepare(p, Clean(p.Country), _errors));
            return (_parameters, _errors);
        }

        private static IFunctionReturn Invalid(List<string> _errors, string _methodName)
            => new FunctionReturn { Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = _errors, HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName };

        #endregion

        public async Task<(PagedResult<CustomerDto> result, IFunctionReturn functionReturn)> GetCustomersAsync(CustomerFilter _filter, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Customer:GetCustomers";
            PagedResult<CustomerDto> _result = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            PaginationParams _paging = null;
            string _search = null;
            SqlParameter _totalCount = null;
            DataTable _dataTable = null;
            #endregion

            try
            {
                _filter ??= new CustomerFilter();
                _paging = new Pagination().GetPagingParams(_filter, SortKeys, "name");
                if (string.IsNullOrWhiteSpace(_filter.SortDirection)) _paging.SortDirection = "ASC";
                _search = string.IsNullOrWhiteSpace(_filter.Search) ? null : "%" + _filter.Search.Trim().EscapeLike() + "%";
                _totalCount = IntOut("@TotalCount");

                (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.CustomerGetPaged, new[]
                {
                    P("@Search", _search), P("@SortBy", _paging.SortBy), P("@SortDirection", _paging.SortDirection),
                    P("@Offset", _paging.Offset), P("@PageSize", _paging.PageSize), _totalCount
                }, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _result = null;
                }
                else
                {
                    _result = new PagedResult<CustomerDto>
                    {
                        Items = _dataTable.MapRows(MapCustomer),
                        Page = _paging.Page,
                        PageSize = _paging.PageSize,
                        TotalCount = OutInt(_totalCount)
                    };
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _result = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_result, _functionReturn);
        }

        public async Task<(CompanyOptions options, IFunctionReturn functionReturn)> GetOptionsAsync(CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Customer:GetOptions";
            CompanyOptions _options = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            #endregion

            try
            {
                (_options, _functionReturn) = await CompanyDetails.GetOptionsAsync(_databaseFunctions, _methodName, _ct);
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _options = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_options, _functionReturn);
        }

        public async Task<(CustomerDto customer, IFunctionReturn functionReturn)> GetCustomerAsync(Guid _id, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Customer:GetCustomer";
            CustomerDto _customer = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            #endregion

            try
            {
                _customer = await GetRowAsync(_id, _ct);
                if (_customer == null)
                {
                    _customer = null;
                    _functionReturn = ApplicationCommonFunctions.NotFound(Messages.NotFound, _methodName);
                }
                else
                {
                    _functionReturn = new FunctionReturn { MethodName = _methodName };
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _customer = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_customer, _functionReturn);
        }

        public async Task<(CustomerDto customer, IFunctionReturn functionReturn)> CreateCustomerAsync(HttpCustomerPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Customer:CreateCustomer";
            CustomerDto _customer = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            List<SqlParameter> _parameters = null;
            List<string> _errors = null;
            Guid _id = default;
            CustomerDto _created = null;
            bool _isDone = false;
            #endregion

            try
            {
                (_parameters, _errors) = Prepare(_params);
                if (_errors.Count > 0)
                {
                    _customer = null;
                    _functionReturn = Invalid(_errors, _methodName);
                }
                else
                {
                    _parameters.Add(P("@AdminUserId", _actorUserId));
                    try
                    {
                        _id = await _databaseFunctions.ExecuteProcedureScalarAsync<Guid>(SP.CustomerCreate, _parameters, _ct);
                    }
                    catch (AppException ex)
                    {
                        _customer = null;
                        _functionReturn = FunctionReturn.Fail(ex.MessageType, ex.Message, ex.HttpStatusCode, _methodName);
                        _isDone = true;
                    }

                    if (_isDone == false)
                    {
                        _created = await GetRowAsync(_id, _ct);
                        await _auditFunctions.LogAsync(_actorUserId, ApplicationEnumeration.AuditAction.Create.ToString(), ApplicationEnumeration.ObjectType.Customer.ToString(),
                            _id.ToString(), null, Snapshot(_created), _ipAddress, _ct);
                        _customer = _created;
                        _functionReturn = new FunctionReturn { MethodName = _methodName, HttpStatusCode = Constants.HttpStatusCodes.Created, Message = new List<string> { "Company added." } };
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _customer = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_customer, _functionReturn);
        }

        public async Task<(CustomerDto customer, IFunctionReturn functionReturn)> UpdateCustomerAsync(Guid _id, HttpCustomerPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Customer:UpdateCustomer";
            CustomerDto _customer = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            List<SqlParameter> _parameters = null;
            List<string> _errors = null;
            CustomerDto _existing = null;
            CustomerDto _updated = null;
            #endregion

            try
            {
                (_parameters, _errors) = Prepare(_params);
                if (_errors.Count > 0)
                {
                    _customer = null;
                    _functionReturn = Invalid(_errors, _methodName);
                }
                else
                {
                    _existing = await GetRowAsync(_id, _ct);
                    if (_existing == null)
                    {
                        _customer = null;
                        _functionReturn = ApplicationCommonFunctions.NotFound(Messages.NotFound, _methodName);
                    }
                    else
                    {
                        _parameters.Add(P("@PublicId", _id));
                        _parameters.Add(P("@AdminUserId", _actorUserId));
                        (_functionReturn, long _) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.CustomerUpdate, _parameters, _methodName, "Company saved.", _ct);
                        if (_functionReturn.Status == false)
                        {
                            _customer = null;
                        }
                        else
                        {
                            _updated = await GetRowAsync(_id, _ct);
                            await _auditFunctions.LogAsync(_actorUserId, ApplicationEnumeration.AuditAction.Update.ToString(), ApplicationEnumeration.ObjectType.Customer.ToString(),
                                _id.ToString(), Snapshot(_existing), Snapshot(_updated), _ipAddress, _ct);
                            _customer = _updated;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _customer = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_customer, _functionReturn);
        }
    }
}
