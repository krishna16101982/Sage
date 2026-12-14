using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.AppFunctions.Interfaces;
using SageAdminApi.AppValidations;
using SageAdminApi.Globals;
using SageAdminApi.Models;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SP = SageAdminApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageAdminApi.AppFunctions
{
    /// <summary>
    /// Lists (dbo.MasterValues): the order form's (billing frequency, billing method, payment method, payment term, currency)
    /// and the company page's (company for, client type, distributor, industry, business type, type of customer). Admins add
    /// values, rename them, reorder them, turn them off and choose each list's default (filled in on a new order form).
    /// </summary>
    public partial class MasterValueFunctions : IMasterValueFunctions
    {
        /// <summary>The lists, in screen order, with their labels.</summary>
        public static readonly (string Type, string Label)[] Lists =
        {
            ("BillingFrequency", "Billing frequency"), ("BillingMethod", "Billing method"),
            ("PaymentMethod", "Payment method"), ("PaymentTerm", "Payment term"), ("Currency", "Currency"), ("PaidMonths", "Paid months"),
            ("CompanyFor", "Company for"), ("ClientType", "Client type"), ("Distributor", "Distributor"),
            ("Industry", "Industry"), ("BusinessType", "Business type"), ("CustomerType", "Type of customer"),
            ("SolutionArea", "Solution area (Cyber Security products)")
        };

        [GeneratedRegex("^[A-Z0-9_]{1,30}$")]
        private static partial Regex CodeRegex();

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly IAuditFunctions _auditFunctions;

        public MasterValueFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, IAuditFunctions __auditFunctions)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            _auditFunctions = __auditFunctions;
        }

        #region Helpers

        private static MasterValueDto Map(DataRow _row) => new MasterValueDto
        {
            Id = _row.GetInt("Id"),
            MasterType = _row.GetText("MasterType"),
            Code = _row.GetText("Code"),
            Name = _row.GetText("Name"),
            SortOrder = _row.GetInt("SortOrder"),
            IsDefault = _row.GetBool("IsDefault"),
            IsActive = _row.GetBool("IsActive"),
            UsedBy = _row.GetInt("UsedBy"),
            UpdatedAtUtc = _row.GetNullableUtc("UpdatedAtUtc")
        };

        /// <summary>Every value (id = null) or one value, with how many orders use it.</summary>
        private async Task<(IFunctionReturn functionReturn, List<MasterValueDto> values)> ReadAsync(int? _id, string _methodName, CancellationToken _ct)
        {
            StringBuilder _sqlQuery = new StringBuilder();
            _sqlQuery.Append(" SELECT m.Id, m.MasterType, m.Code, m.Name, m.SortOrder, m.IsDefault, m.IsActive, m.UpdatedAtUtc, ");
            _sqlQuery.Append("        (SELECT COUNT(*) FROM dbo.Sales s WHERE s.BillingFrequencyId = m.Id OR s.BillingMethodId = m.Id ");
            _sqlQuery.Append("                                             OR s.PaymentMethodId = m.Id OR s.PaymentTermId = m.Id OR s.CurrencyId = m.Id) ");
            _sqlQuery.Append("        + (SELECT COUNT(*) FROM dbo.Customers c WHERE c.IsActive = 1 AND (c.IndustryId = m.Id OR c.BusinessTypeId = m.Id OR c.CustomerTypeId = m.Id ");
            _sqlQuery.Append("                                             OR c.CompanyForId = m.Id OR c.ClientTypeId = m.Id OR c.DistributorId = m.Id)) ");
            // Products (DDL 054): their solution area and distributor.
            _sqlQuery.Append("        + (SELECT COUNT(*) FROM dbo.Products p WHERE p.SolutionAreaId = m.Id OR p.DistributorId = m.Id) ");
            // Paid months (DDL 050): order-form orders paid for that many months.
            _sqlQuery.Append("        + CASE WHEN m.MasterType = 'PaidMonths' THEN (SELECT COUNT(*) FROM dbo.Sales s WHERE s.BillingFrequencyId IS NOT NULL ");
            _sqlQuery.Append("               AND CASE s.DurationUnit WHEN 'Year' THEN 12 WHEN 'Quarter' THEN 3 ELSE 1 END * s.DurationCount = TRY_CAST(m.Code AS INT)) ELSE 0 END AS UsedBy ");
            _sqlQuery.Append(" FROM dbo.MasterValues m ");
            if (_id.HasValue) _sqlQuery.Append(" WHERE m.Id = @id ");
            _sqlQuery.Append(" ORDER BY m.MasterType, m.SortOrder, m.Name ");

            (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                _sqlQuery.ToString(), _id.HasValue ? new[] { P("@id", _id.Value) } : null, _methodName, _ct);
            return (_functionReturn, _dataTable.MapRows(Map));
        }

        private static IFunctionReturn Invalid(List<string> _errors, string _methodName)
            => new FunctionReturn { Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = _errors, HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName };

        private static object Snapshot(MasterValueDto v) => v == null ? null : new { v.MasterType, v.Code, v.Name, v.SortOrder, v.IsDefault, v.IsActive };

        #endregion

        public async Task<(List<MasterList> lists, IFunctionReturn functionReturn)> GetListsAsync(CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:MasterValue:GetLists";
            List<MasterList> _lists = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            List<MasterValueDto> _values = null;
            #endregion

            try
            {
                (_functionReturn, _values) = await ReadAsync(null, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _lists = null;
                }
                else
                {
                    _lists = Lists.Select(l => new MasterList
                    {
                        MasterType = l.Type,
                        Label = l.Label,
                        Values = _values.Where(v => v.MasterType == l.Type).ToList()
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _lists = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_lists, _functionReturn);
        }

        public async Task<(MasterValueDto value, IFunctionReturn functionReturn)> SaveAsync(int? _id, HttpMasterValuePostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = _id.HasValue ? "F:MasterValue:Update" : "F:MasterValue:Create";
            MasterValueDto _value = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            string _type = null;
            string _code = null;
            string _name = null;
            List<string> _errors = null;
            MasterValueDto _existing = null;
            IFunctionReturn _read = null;
            List<MasterValueDto> _found = null;
            long _newId = 0;
            IFunctionReturn _reread = null;
            List<MasterValueDto> _after = null;
            MasterValueDto _saved = null;
            bool _isDone = false;
            #endregion

            try
            {
                _params ??= new HttpMasterValuePostParams();
                _type = _params.MasterType?.Trim();
                _code = _params.Code?.Trim().ToUpperInvariant();
                _name = Clean(_params.Name);
                _errors = new List<string>();
                if (!Lists.Any(l => l.Type == _type)) _errors.Add("Choose a list.");
                if (string.IsNullOrEmpty(_code) || !CodeRegex().IsMatch(_code)) _errors.Add("Code: 1 to 30 capital letters, digits or _.");
                else if (_type == "PaidMonths" && !(int.TryParse(_code, out int _months) && _months >= 1 && _months <= 120 && _code == _months.ToString()))
                    _errors.Add("Paid months: the code is the number of months, 1 to 120.");
                if (string.IsNullOrEmpty(_name) || _name.Length > 100) _errors.Add("Name is required (up to 100 characters).");
                if (_params.SortOrder < 0 || _params.SortOrder > 10000) _errors.Add("Order must be between 0 and 10000.");
                if (_errors.Count > 0)
                {
                    _value = null;
                    _functionReturn = Invalid(_errors, _methodName);
                }
                else
                {
                    _existing = null;
                    if (_id.HasValue)
                    {
                        (_read, _found) = await ReadAsync(_id, _methodName, _ct);
                        if (_read.Status == false)
                        {
                            _value = null;
                            _functionReturn = _read;
                            _isDone = true;
                        }
                        else
                        {
                            _existing = _found.FirstOrDefault();
                            if (_existing == null)
                            {
                                _value = null;
                                _functionReturn = ApplicationCommonFunctions.NotFound("List value not found.", _methodName);
                                _isDone = true;
                            }
                        }
                    }

                    if (_isDone == false)
                    {
                        (_functionReturn, _newId) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.MasterValueSave, new[]
                        {
                            P("@Id", _id), P("@MasterType", _type), P("@Code", _code), P("@Name", _name), P("@SortOrder", _params.SortOrder),
                            P("@IsDefault", _params.IsDefault), P("@IsActive", _params.IsActive), P("@ActorUserId", _actorUserId)
                        }, _methodName, _id.HasValue ? "List value saved." : "List value added.", _ct);
                        if (_functionReturn.Status == false)
                        {
                            _value = null;
                        }
                        else
                        {
                            (_reread, _after) = await ReadAsync((int)_newId, _methodName, _ct);
                            EnsureRead(_reread);
                            _saved = _after[0];
                            await _auditFunctions.LogAsync(_actorUserId, (_id.HasValue ? ApplicationEnumeration.AuditAction.Update : ApplicationEnumeration.AuditAction.Create).ToString(),
                                ApplicationEnumeration.ObjectType.MasterValue.ToString(), _saved.Id.ToString(), Snapshot(_existing), Snapshot(_saved), _ipAddress, _ct);
                            if (!_id.HasValue) _functionReturn.HttpStatusCode = Constants.HttpStatusCodes.Created;
                            _value = _saved;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _value = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_value, _functionReturn);
        }
    }
}
