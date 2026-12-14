using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.AppValidations;
using SageUserApi.Models;
using SP = SageUserApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageUserApi.AppFunctions
{
    /// <summary>
    /// The State and City drop-downs of Add company and the lead pages when the User Panel signs in from Sage's own
    /// database (DDL 059; admins keep the lists in Admin Panel > Settings > States and cities).
    /// </summary>
    public class PlaceFunctions : IPlaceFunctions
    {
        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;

        public PlaceFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
        }

        private static PlaceOption Map(DataRow _row) => new PlaceOption { Id = _row.GetInt("Id"), Name = _row.GetText("Name") };

        public async Task<(List<PlaceOption> states, IFunctionReturn functionReturn)> GetStatesAsync(CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Place:GetStates";
            List<PlaceOption> _states = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            DataTable _dataTable = null;
            #endregion

            try
            {
                (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.StateGetAll, new[] { P("@ActiveOnly", true) }, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _states = null;
                }
                else
                {
                    _states = _dataTable.MapRows(Map);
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

        public async Task<(List<PlaceOption> cities, IFunctionReturn functionReturn)> GetCitiesAsync(int _stateId, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Place:GetCities";
            List<PlaceOption> _cities = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            DataTable _dataTable = null;
            #endregion

            try
            {
                (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.CityGetByState, new[] { P("@StateId", _stateId) }, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _cities = null;
                }
                else
                {
                    _cities = _dataTable.MapRows(Map);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _cities = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_cities, _functionReturn);
        }
    }
}
