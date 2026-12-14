using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.CompanyApi;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageUserApi.Models;
using Msg = SageUserApi.Globals.ApplicationConstants.Messages;

namespace SageUserApi.AppFunctions
{

    public interface ICompanyApiLookups
    {
        /// <summary>The signed-in person's i2k2 login, or a failure telling them to sign in again.</summary>
        (CompanyApiLogin login, IFunctionReturn failure) LoginOf(SalesUserContext _user, string _methodName);
        /// <summary>One i2k2 list (cached for an hour; Cities per state). Throws CompanyApiException.</summary>
        Task<IReadOnlyList<CompanyApiListItem>> ListAsync(string _apiName, CompanyApiLogin _login, string _stateId, CancellationToken _ct);
        Task<(CompanyApiLists lists, IFunctionReturn functionReturn)> GetListsAsync(SalesUserContext _user, CancellationToken _ct);
        Task<(IReadOnlyList<CompanyApiListItem> cities, IFunctionReturn functionReturn)> GetCitiesAsync(SalesUserContext _user, string _stateId, CancellationToken _ct);
    }

    /// <summary>The i2k2 lists kept in memory (one instance for the API): list name (+ state) → when it expires, its values.</summary>
    public class CompanyApiListCache
    {
        public ConcurrentDictionary<string, (DateTime expires, IReadOnlyList<CompanyApiListItem> items)> Lists { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The i2k2 lists (states, cities, industries, business types, types of customer), read with the signed-in person's
    /// i2k2 login and kept in memory for an hour (CompanyApiListCache): they rarely change and i2k2 is slow to answer.
    /// </summary>
    public class CompanyApiLookups : ICompanyApiLookups
    {
        private static readonly TimeSpan CacheFor = TimeSpan.FromHours(1);
        private readonly ICompanyApiClient _companyApi;
        private readonly ICompanyApiUserLogins _logins;
        private readonly ILoggerFunctions _loggerFunctions;
        private readonly ConcurrentDictionary<string, (DateTime expires, IReadOnlyList<CompanyApiListItem> items)> _cache;

        public CompanyApiLookups(ICompanyApiClient __companyApi, ICompanyApiUserLogins __logins, ILoggerFunctions __loggerFunctions, CompanyApiListCache __cache)
        {
            _companyApi = __companyApi;
            _logins = __logins;
            _loggerFunctions = __loggerFunctions;
            _cache = __cache.Lists;
        }

        public (CompanyApiLogin login, IFunctionReturn failure) LoginOf(SalesUserContext _user, string _methodName)
        {
            #region Local Variables
            CompanyApiLogin _login = _logins.Get(_user.Id);
            IFunctionReturn _functionReturn = new FunctionReturn();
            #endregion

            if (_login != null)
            {
                _functionReturn = null;
            }
            else
            {
                _login = null;
                _functionReturn = FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, Msg.I2k2SignInNeeded, Constants.HttpStatusCodes.BadRequest, _methodName);
            }

            return (_login, _functionReturn);
        }

        public async Task<IReadOnlyList<CompanyApiListItem>> ListAsync(string _apiName, CompanyApiLogin _login, string _stateId, CancellationToken _ct)
        {
            string _key = _apiName + "|" + (_stateId ?? string.Empty);
            DateTime _now = DateTime.UtcNow;
            if (_cache.TryGetValue(_key, out var _hit) && _hit.expires > _now) return _hit.items;

            // The city API takes the state's id as "state_id" (as in the working request: {..., "state_id":"7"}).
            IReadOnlyList<KeyValuePair<string, string>> _extra = _stateId == null ? null : new[]
            {
                new KeyValuePair<string, string>("state_id", _stateId)
            };
            IReadOnlyList<CompanyApiListItem> _items = await _companyApi.GetListAsync(_apiName, _login, _extra, _ct);
            if (_items.Count > 0) _cache[_key] = (_now.Add(CacheFor), _items);
            return _items;
        }

        private static IFunctionReturn Unavailable(CompanyApiException ex, string _methodName)
            => FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, string.Format(Msg.I2k2Unavailable, ex.Message), "503", _methodName);

        public async Task<(CompanyApiLists lists, IFunctionReturn functionReturn)> GetListsAsync(SalesUserContext _user, CancellationToken _ct)
        {
            #region Local Variables
            string _methodName = "F:CompanyApi:GetLists";
            CompanyApiLists _lists = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            CompanyApiLogin _login = null;
            IFunctionReturn _failure = null;
            Task<IReadOnlyList<CompanyApiListItem>> _states = null;
            Task<IReadOnlyList<CompanyApiListItem>> _industries = null;
            Task<IReadOnlyList<CompanyApiListItem>> _businessTypes = null;
            Task<IReadOnlyList<CompanyApiListItem>> _customerTypes = null;
            bool _isDone = false;
            #endregion

            (_login, _failure) = LoginOf(_user, _methodName);
            if (_failure != null)
            {
                _lists = null;
                _functionReturn = _failure;
            }
            else
            {
                // Asked together: i2k2 can take seconds per call.
                _states = ListAsync(CompanyApiNames.States, _login, null, _ct);
                _industries = ListAsync(CompanyApiNames.Industries, _login, null, _ct);
                _businessTypes = ListAsync(CompanyApiNames.BusinessTypes, _login, null, _ct);
                _customerTypes = ListAsync(CompanyApiNames.CustomerTypes, _login, null, _ct);

                _lists = new CompanyApiLists();
                try
                {
                    _lists.States = (await _states).ToList();
                }
                catch (CompanyApiException ex)
                {
                    _loggerFunctions.Error(_methodName, ex.Message, ex);
                    _lists = null;
                    _functionReturn = Unavailable(ex, _methodName);
                    _isDone = true;
                }
                if (_isDone == false)
                {
                    // Each other list on its own: one that fails or comes back empty is a warning on the page (saying why), and
                    // the rest still load. Industry stays required when adding the company.
                    foreach ((Task<IReadOnlyList<CompanyApiListItem>> _task, List<CompanyApiListItem> _target, string _label) in new[]
                    {
                        (_industries, _lists.Industries, "industry"),
                        (_businessTypes, _lists.BusinessTypes, "business type"), (_customerTypes, _lists.CustomerTypes, "type of customer")
                    })
                    {
                        try
                        {
                            _target.AddRange(await _task);
                            if (_target.Count == 0) _lists.Warnings.Add($"i2k2 sent an empty {_label} list.");
                        }
                        catch (CompanyApiException ex)
                        {
                            _loggerFunctions.Warning(_methodName, $"i2k2 {_label} list: {ex.Message}");
                            _lists.Warnings.Add($"The i2k2 {_label} list could not be loaded: {ex.Message}");
                        }
                    }
                    _functionReturn = new FunctionReturn { MethodName = _methodName };
                }
            }

            return (_lists, _functionReturn);
        }

        public async Task<(IReadOnlyList<CompanyApiListItem> cities, IFunctionReturn functionReturn)> GetCitiesAsync(SalesUserContext _user, string _stateId, CancellationToken _ct)
        {
            #region Local Variables
            string _methodName = "F:CompanyApi:GetCities";
            IReadOnlyList<CompanyApiListItem> _cities = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            CompanyApiLogin _login = null;
            IFunctionReturn _failure = null;
            #endregion

            if (string.IsNullOrWhiteSpace(_stateId) || _stateId.Trim().Length > 20)
            {
                _cities = null;
                _functionReturn = FunctionReturn.Fail(Constants.ReturnMessageTypes.ValidationError, string.Format(Msg.I2k2ChooseFromList, "state"), Constants.HttpStatusCodes.BadRequest, _methodName);
            }
            else
            {
                (_login, _failure) = LoginOf(_user, _methodName);
                if (_failure != null)
                {
                    _cities = null;
                    _functionReturn = _failure;
                }
                else
                {
                    try
                    {
                        _cities = await ListAsync(CompanyApiNames.Cities, _login, _stateId.Trim(), _ct);
                        _functionReturn = new FunctionReturn { MethodName = _methodName };
                    }
                    catch (CompanyApiException ex)
                    {
                        _loggerFunctions.Error(_methodName, ex.Message, ex);
                        _cities = null;
                        _functionReturn = Unavailable(ex, _methodName);
                    }
                }
            }

            return (_cities, _functionReturn);
        }
    }
}
