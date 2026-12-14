using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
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
    /// Lead lists (DDL 035), one table each: products, lead sources and billing cycles of the User Panel's lead form.
    /// Admins add values, rename them, reorder them and turn them off. Lead status and lead type are fixed lists.
    /// </summary>
    public class LeadListFunctions : ILeadListFunctions
    {
        /// <summary>The lists, in screen order: code, label, table (fixed names, never from input).</summary>
        public static readonly (string List, string Label, string Table, string LeadColumn)[] Lists =
        {
            ("Product", "Products", "dbo.LeadProducts", "ProductId"),
            ("Source", "Lead sources", "dbo.LeadSources", "SourceId"),
            ("BillingCycle", "Billing cycles", "dbo.LeadBillingCycles", "BillingCycleId")
        };

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly IAuditFunctions _auditFunctions;

        public LeadListFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, IAuditFunctions __auditFunctions)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            _auditFunctions = __auditFunctions;
        }

        #region Helpers

        /// <summary>Every value of every list (_list = null) or one value, with how many leads use it.</summary>
        private async Task<(IFunctionReturn functionReturn, List<LeadListValueDto> values)> ReadAsync(string _list, int? _id, string _methodName, CancellationToken _ct)
        {
            StringBuilder _sqlQuery = new StringBuilder();
            bool _first = true;
            foreach (var l in Lists.Where(x => _list == null || x.List == _list))
            {
                if (!_first) _sqlQuery.Append(" UNION ALL ");
                _first = false;
                _sqlQuery.Append($" SELECT '{l.List}' AS List, v.Id, v.Name, v.SortOrder, v.IsActive, v.UpdatedAtUtc, ");
                // Products have a product category (DDL 055); the other lists have none.
                _sqlQuery.Append(l.List == "Product"
                    ? " v.CategoryId, (SELECT c.Name FROM dbo.ProductCategories c WHERE c.Id = v.CategoryId) AS CategoryName, "
                    : " CAST(NULL AS BIGINT) AS CategoryId, CAST(NULL AS NVARCHAR(100)) AS CategoryName, ");
                // A lead can have several products (DDL 046, dbo.LeadProductLinks); the other lists are one column of the lead.
                if (l.List == "Product")
                    _sqlQuery.Append("        (SELECT COUNT(*) FROM dbo.LeadProductLinks k JOIN dbo.Leads ld ON ld.Id = k.LeadId WHERE k.LeadProductId = v.Id AND ld.IsDeleted = 0) AS UsedBy ");
                else
                    _sqlQuery.Append($"        (SELECT COUNT(*) FROM dbo.Leads ld WHERE ld.{l.LeadColumn} = v.Id AND ld.IsDeleted = 0) AS UsedBy ");
                _sqlQuery.Append($" FROM {l.Table} v ");
                if (_id.HasValue) _sqlQuery.Append(" WHERE v.Id = @id ");
            }
            _sqlQuery.Append(" ORDER BY List, SortOrder, Name ");

            (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                _sqlQuery.ToString(), _id.HasValue ? new[] { P("@id", _id.Value) } : null, _methodName, _ct);
            return (_functionReturn, _dataTable.MapRows(_row => new LeadListValueDto
            {
                List = _row.GetText("List"),
                Id = _row.GetInt("Id"),
                Name = _row.GetText("Name"),
                SortOrder = _row.GetInt("SortOrder"),
                IsActive = _row.GetBool("IsActive"),
                UsedBy = _row.GetInt("UsedBy"),
                CategoryId = _row.IsNull("CategoryId") ? null : _row.GetLong("CategoryId"),
                CategoryName = _row.GetText("CategoryName"),
                UpdatedAtUtc = _row.GetNullableUtc("UpdatedAtUtc")
            }));
        }

        private static IFunctionReturn Invalid(List<string> _errors, string _methodName)
            => new FunctionReturn { Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = _errors, HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName };

        private static object Snapshot(LeadListValueDto v) => v == null ? null : new { v.List, v.Name, v.SortOrder, v.IsActive, v.CategoryName };

        #endregion

        public async Task<(List<LeadList> lists, IFunctionReturn functionReturn)> GetListsAsync(CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:LeadList:GetLists";
            List<LeadList> _lists = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            List<LeadListValueDto> _values = null;
            IFunctionReturn _readCategories = null;
            DataTable _categories = null;
            List<LeadListCategory> _categoryList = null;
            #endregion

            try
            {
                (_functionReturn, _values) = await ReadAsync(null, null, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _lists = null;
                }
                else
                {
                    // The product categories, for the Products list's category drop-down.
                    (_readCategories, _categories) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                        " SELECT Id, Name, IsActive FROM dbo.ProductCategories ORDER BY SortOrder, Name ", null, _methodName, _ct);
                    EnsureRead(_readCategories);
                    _categoryList = _categories.MapRows(_row => new LeadListCategory
                    {
                        Id = _row.GetLong("Id"), Name = _row.GetText("Name"), IsActive = _row.GetBool("IsActive")
                    });
                    _lists = Lists.Select(l => new LeadList
                    {
                        List = l.List, Label = l.Label, Values = _values.Where(v => v.List == l.List).ToList(),
                        Categories = l.List == "Product" ? _categoryList : null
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

        public async Task<(LeadListValueDto value, IFunctionReturn functionReturn)> SaveAsync(int? _id, HttpLeadListValuePostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = _id.HasValue ? "F:LeadList:Update" : "F:LeadList:Create";
            LeadListValueDto _value = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            string _list = null;
            string _name = null;
            List<string> _errors = null;
            LeadListValueDto _existing = null;
            IFunctionReturn _read = null;
            List<LeadListValueDto> _found = null;
            long _newId = 0;
            IFunctionReturn _reread = null;
            List<LeadListValueDto> _after = null;
            LeadListValueDto _saved = null;
            bool _isDone = false;
            #endregion

            try
            {
                _params ??= new HttpLeadListValuePostParams();
                _list = _params.List?.Trim();
                _name = Clean(_params.Name);
                _errors = new List<string>();
                if (!Lists.Any(l => l.List == _list)) _errors.Add("Choose a list.");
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
                        (_read, _found) = await ReadAsync(_list, _id, _methodName, _ct);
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
                        (_functionReturn, _newId) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.LeadListValueSave, new[]
                        {
                            P("@List", _list), P("@Id", _id), P("@Name", _name), P("@SortOrder", _params.SortOrder),
                            P("@IsActive", _params.IsActive), P("@ActorUserId", _actorUserId),
                            P("@CategoryId", _list == "Product" && _params.CategoryId > 0 ? _params.CategoryId : null)
                        }, _methodName, _id.HasValue ? "List value saved." : "List value added.", _ct);
                        if (_functionReturn.Status == false)
                        {
                            _value = null;
                        }
                        else
                        {
                            (_reread, _after) = await ReadAsync(_list, (int)_newId, _methodName, _ct);
                            EnsureRead(_reread);
                            _saved = _after[0];
                            await _auditFunctions.LogAsync(_actorUserId, (_id.HasValue ? ApplicationEnumeration.AuditAction.Update : ApplicationEnumeration.AuditAction.Create).ToString(),
                                ApplicationEnumeration.ObjectType.LeadListValue.ToString(), $"{_saved.List}:{_saved.Id}", Snapshot(_existing), Snapshot(_saved), _ipAddress, _ct);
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
