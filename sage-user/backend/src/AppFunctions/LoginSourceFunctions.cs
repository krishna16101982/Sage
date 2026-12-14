using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.Globals;
using SageUserApi.Models;
using SP = SageUserApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageUserApi.AppFunctions
{
    /// <summary>
    /// Where the User Panel signs in, searches companies and adds them. Normally the Admin Panel setting Auth.LoginSource
    /// (Settings > User Panel), read again at most every AuthSettings:LoginSourceCacheSeconds (30) seconds, so a change
    /// there needs no restart. When the server's settings file sets AuthSettings:LoginSource, that value is used instead
    /// (tests, or to force one source). Anything unknown, or the database not answering, means Database.
    /// </summary>
    public class LoginSourceFunctions : ILoginSourceFunctions
    {
        public const string SettingKey = "Auth.LoginSource";

        // Shared by every request: the value last read and when.
        private static readonly object Gate = new object();
        private static string _cachedValue;
        private static DateTime _readAtUtc;

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly AuthSettings _authSettings;

        public LoginSourceFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, IOptions<AuthSettings> __authSettings)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            _authSettings = __authSettings.Value;
        }

        private static string Normalize(string _value)
            => string.Equals(_value?.Trim(), ApplicationConstants.LoginSources.CompanyApi, StringComparison.OrdinalIgnoreCase)
                ? ApplicationConstants.LoginSources.CompanyApi
                : ApplicationConstants.LoginSources.Database;

        public async Task<string> GetAsync(CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:LoginSource:Get";
            string _source = null;
            string _fromFile = _authSettings.LoginSource?.Trim();
            int _seconds = Math.Max(0, _authSettings.LoginSourceCacheSeconds);
            IFunctionReturn _functionReturn = null;
            DataTable _dataTable = null;
            DataRow _row = null;
            #endregion

            if (!string.IsNullOrEmpty(_fromFile))
            {
                // The server's settings file decides.
                _source = Normalize(_fromFile);
            }
            else
            {
                lock (Gate)
                {
                    if (_cachedValue != null && DateTime.UtcNow - _readAtUtc < TimeSpan.FromSeconds(_seconds)) _source = _cachedValue;
                }
                if (_source == null)
                {
                    try
                    {
                        (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.SettingGetValue,
                            new[] { P("@SettingKey", SettingKey) }, _methodName, _ct);
                        EnsureRead(_functionReturn);
                        _row = _dataTable.FirstRow();
                        _source = Normalize(_row?.GetText("SettingValue"));
                        lock (Gate)
                        {
                            _cachedValue = _source;
                            _readAtUtc = DateTime.UtcNow;
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _loggerFunctions.Error(_methodName, "The sign-in source could not be read: " + ex.Message, ex);
                        lock (Gate)
                        {
                            _source = _cachedValue ?? ApplicationConstants.LoginSources.Database;
                        }
                    }
                }
            }

            return _source;
        }

        public async Task<bool> UsesCompanyApiAsync(CancellationToken _ct = default)
            => await GetAsync(_ct) == ApplicationConstants.LoginSources.CompanyApi;
    }
}
