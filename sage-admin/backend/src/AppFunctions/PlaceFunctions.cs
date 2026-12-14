using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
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
    /// States / union territories and their cities (DDL 059). The User Panel's Add company and lead pages pick State and
    /// City from these lists when it signs in from Sage's own database. Admins add values, rename them and turn them off;
    /// nothing is deleted, and companies keep the names they were saved with.
    /// </summary>
    public class PlaceFunctions : IPlaceFunctions
    {
        private const int MaxNameLength = 100;
        private static readonly string[] SortKeys = { "name" };

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly IAuditFunctions _auditFunctions;

        public PlaceFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, IAuditFunctions __auditFunctions)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            _auditFunctions = __auditFunctions;
        }

        #region Helpers

        private static StateDto MapState(DataRow _row) => new StateDto
        {
            Id = _row.GetInt("Id"),
            Name = _row.GetText("Name"),
            SortOrder = _row.GetInt("SortOrder"),
            IsActive = _row.GetBool("IsActive"),
            CityCount = _row.GetInt("CityCount"),
            ActiveCityCount = _row.GetInt("ActiveCityCount"),
            UsedBy = _row.GetInt("UsedBy"),
            UpdatedAtUtc = _row.GetNullableUtc("UpdatedAtUtc")
        };

        private static CityDto MapCity(DataRow _row) => new CityDto
        {
            Id = _row.GetInt("Id"),
            StateId = _row.GetInt("StateId"),
            StateName = _row.GetText("StateName"),
            StateIsActive = _row.GetBool("StateIsActive"),
            Name = _row.GetText("Name"),
            IsActive = _row.GetBool("IsActive"),
            UsedBy = _row.GetInt("UsedBy"),
            UpdatedAtUtc = _row.GetNullableUtc("UpdatedAtUtc")
        };

        /// <summary>Every state, on and off.</summary>
        private async Task<(IFunctionReturn functionReturn, List<StateDto> states)> ReadStatesAsync(string _methodName, CancellationToken _ct)
        {
            (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.StateGetAll,
                new[] { P("@ActiveOnly", false) }, _methodName, _ct);
            return (_functionReturn, _functionReturn.Status ? _dataTable.MapRows(MapState) : new List<StateDto>());
        }

        /// <summary>One city, or null.</summary>
        private async Task<CityDto> ReadCityAsync(int _id, string _methodName, CancellationToken _ct)
        {
            SqlParameter _totalCount = IntOut("@TotalCount");
            (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.CityGetPaged, new[]
            {
                P("@Id", _id), P("@Offset", 0), P("@PageSize", 1), _totalCount
            }, _methodName, _ct);
            EnsureRead(_functionReturn);
            return _dataTable.MapRows(MapCity).FirstOrDefault();
        }

        private static IFunctionReturn Invalid(List<string> _errors, string _methodName)
            => new FunctionReturn { Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = _errors, HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName };

        private static object Snapshot(StateDto s) => s == null ? null : new { s.Name, s.SortOrder, s.IsActive };
        private static object Snapshot(CityDto c) => c == null ? null : new { State = c.StateName, c.Name, c.IsActive };

        #endregion

        public async Task<(List<StateDto> states, IFunctionReturn functionReturn)> GetStatesAsync(CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Place:GetStates";
            List<StateDto> _states = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            #endregion

            try
            {
                (_functionReturn, _states) = await ReadStatesAsync(_methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _states = null;
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _states = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_states, _functionReturn);
        }

        public async Task<(StateDto state, IFunctionReturn functionReturn)> SaveStateAsync(int? _id, HttpStatePostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = _id.HasValue ? "F:Place:UpdateState" : "F:Place:CreateState";
            StateDto _state = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            string _name = null;
            List<string> _errors = null;
            IFunctionReturn _read = null;
            List<StateDto> _states = null;
            StateDto _before = null;
            long _savedId = 0;
            #endregion

            try
            {
                _params ??= new HttpStatePostParams();
                _name = Clean(_params.Name);
                _errors = new List<string>();
                if (string.IsNullOrEmpty(_name) || _name.Length > MaxNameLength) _errors.Add($"Name is required (up to {MaxNameLength} characters).");
                if (_params.SortOrder < 0 || _params.SortOrder > 10000) _errors.Add("Order must be between 0 and 10000.");
                if (_errors.Count > 0)
                {
                    _state = null;
                    _functionReturn = Invalid(_errors, _methodName);
                }
                else
                {
                    (_read, _states) = await ReadStatesAsync(_methodName, _ct);
                    EnsureRead(_read);
                    _before = _id.HasValue ? _states.FirstOrDefault(s => s.Id == _id.Value) : null;
                    if (_id.HasValue && _before == null)
                    {
                        _state = null;
                        _functionReturn = ApplicationCommonFunctions.NotFound("State not found.", _methodName);
                    }
                    else
                    {
                        (_functionReturn, _savedId) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.StateSave, new[]
                        {
                            P("@Id", _id), P("@Name", _name), P("@SortOrder", _params.SortOrder), P("@IsActive", _params.IsActive), P("@ActorUserId", _actorUserId)
                        }, _methodName, _id.HasValue ? "State saved." : "State added.", _ct);
                        if (_functionReturn.Status == false)
                        {
                            _state = null;
                        }
                        else
                        {
                            (_read, _states) = await ReadStatesAsync(_methodName, _ct);
                            EnsureRead(_read);
                            _state = _states.First(s => s.Id == (int)_savedId);
                            await _auditFunctions.LogAsync(_actorUserId, (_id.HasValue ? ApplicationEnumeration.AuditAction.Update : ApplicationEnumeration.AuditAction.Create).ToString(),
                                ApplicationEnumeration.ObjectType.State.ToString(), _state.Id.ToString(), Snapshot(_before), Snapshot(_state), _ipAddress, _ct);
                            if (!_id.HasValue) _functionReturn.HttpStatusCode = Constants.HttpStatusCodes.Created;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _state = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_state, _functionReturn);
        }

        public async Task<(PagedResult<CityDto> result, IFunctionReturn functionReturn)> GetCitiesAsync(CityFilter _filter, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Place:GetCities";
            PagedResult<CityDto> _result = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            PaginationParams _paging = null;
            string _status = null;
            string _search = null;
            SqlParameter _totalCount = null;
            DataTable _dataTable = null;
            #endregion

            try
            {
                _filter ??= new CityFilter();
                _paging = new Pagination().GetPagingParams(_filter, SortKeys, "name");
                _status = _filter.Status == ApplicationDatabaseConstants.Status.Active || _filter.Status == ApplicationDatabaseConstants.Status.Inactive ? _filter.Status : null;
                _search = string.IsNullOrWhiteSpace(_filter.Search) ? null : "%" + _filter.Search.Trim().EscapeLike() + "%";
                _totalCount = IntOut("@TotalCount");
                (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.CityGetPaged, new[]
                {
                    P("@StateId", _filter.StateId > 0 ? _filter.StateId : null), P("@Search", _search), P("@Status", _status),
                    P("@Offset", _paging.Offset), P("@PageSize", _paging.PageSize), _totalCount
                }, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _result = null;
                }
                else
                {
                    _result = new PagedResult<CityDto>
                    {
                        Items = _dataTable.MapRows(MapCity),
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

        public async Task<(CityDto city, IFunctionReturn functionReturn)> SaveCityAsync(int? _id, HttpCityPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = _id.HasValue ? "F:Place:UpdateCity" : "F:Place:CreateCity";
            CityDto _city = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            string _name = null;
            List<string> _errors = null;
            CityDto _before = null;
            long _savedId = 0;
            #endregion

            try
            {
                _params ??= new HttpCityPostParams();
                _name = Clean(_params.Name);
                _errors = new List<string>();
                if (_params.StateId <= 0) _errors.Add("Choose the state.");
                if (string.IsNullOrEmpty(_name) || _name.Length > MaxNameLength) _errors.Add($"Name is required (up to {MaxNameLength} characters).");
                if (_errors.Count > 0)
                {
                    _city = null;
                    _functionReturn = Invalid(_errors, _methodName);
                }
                else
                {
                    _before = _id.HasValue ? await ReadCityAsync(_id.Value, _methodName, _ct) : null;
                    if (_id.HasValue && _before == null)
                    {
                        _city = null;
                        _functionReturn = ApplicationCommonFunctions.NotFound("City not found.", _methodName);
                    }
                    else
                    {
                        // The procedure checks the state (active, or the city's own) and duplicates in that state under one lock.
                        (_functionReturn, _savedId) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.CitySave, new[]
                        {
                            P("@Id", _id), P("@StateId", _params.StateId), P("@Name", _name), P("@IsActive", _params.IsActive), P("@ActorUserId", _actorUserId)
                        }, _methodName, _id.HasValue ? "City saved." : "City added.", _ct);
                        if (_functionReturn.Status == false)
                        {
                            _city = null;
                        }
                        else
                        {
                            _city = await ReadCityAsync((int)_savedId, _methodName, _ct);
                            await _auditFunctions.LogAsync(_actorUserId, (_id.HasValue ? ApplicationEnumeration.AuditAction.Update : ApplicationEnumeration.AuditAction.Create).ToString(),
                                ApplicationEnumeration.ObjectType.City.ToString(), _city.Id.ToString(), Snapshot(_before), Snapshot(_city), _ipAddress, _ct);
                            if (!_id.HasValue) _functionReturn.HttpStatusCode = Constants.HttpStatusCodes.Created;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _city = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_city, _functionReturn);
        }
    }
}
