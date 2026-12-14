using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.AppValidations;
using SageCommonLib.CompanyApi;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Security;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.AppValidations;
using SageUserApi.Globals;
using SageUserApi.Models;
using SageUserApi.Models.HttpPost;
using SP = SageUserApi.Globals.ApplicationDatabaseConstants.StoredProcedures;
using static SageCommonLib.AppFunctions.Sql;

namespace SageUserApi.AppFunctions
{
    /// <summary>
    /// User Panel sign-in for sales users: login with lockout, refresh-token rotation with reuse detection, logout,
    /// change password and "who am I". Same rules as the Admin API, against dbo.SalesUsers and its own token tables.
    /// </summary>
    public class AuthFunctions : IAuthFunctions
    {
        private const int SqlErrorTokenAlreadyUsed = 50001;
        private static string _dummyHash;
        private static readonly object _dummyHashLock = new object();

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly ITokenFunctions _tokenFunctions;
        private readonly JwtIssuerOptions _jwtIssuerOptions;
        private readonly AuthSettings _authSettings;
        private readonly IPasswordResetNotifier _passwordResetNotifier;
        private readonly ICompanyApiClient _companyApi;
        private readonly ICompanyApiUserLogins _companyApiLogins;
        private readonly ILoginSourceFunctions _loginSource;

        public AuthFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, ITokenFunctions __tokenFunctions,
            IOptions<JwtIssuerOptions> __jwtIssuerOptions, IOptions<AuthSettings> __authSettings, IPasswordResetNotifier __passwordResetNotifier,
            ICompanyApiClient __companyApi, ICompanyApiUserLogins __companyApiLogins, ILoginSourceFunctions __loginSource)
        {
            _loginSource = __loginSource;
            _companyApi = __companyApi;
            _companyApiLogins = __companyApiLogins;
            _passwordResetNotifier = __passwordResetNotifier;
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            _tokenFunctions = __tokenFunctions;
            _jwtIssuerOptions = __jwtIssuerOptions.Value;
            _authSettings = __authSettings.Value;
        }

        #region Helpers

        /// <summary>A failed write inside a login/refresh/password flow is a system error: the caller's catch turns it into a 500.</summary>
        private static void EnsureOk((IFunctionReturn functionReturn, long retValue) _result)
        {
            if (!_result.functionReturn.Status) throw new InvalidOperationException(string.Join("; ", _result.functionReturn.Message));
        }

        private static IFunctionReturn Unauthorized(string _message, string _methodName)
            => FunctionReturn.Fail(Constants.ReturnMessageTypes.TokenError, _message, Constants.HttpStatusCodes.Unauthorized, _methodName);

        private static SalesUser MapUser(DataRow _row) => new SalesUser
        {
            Id = _row.GetLong("Id"),
            PublicId = _row.GetGuid("PublicId"),
            FirstName = _row.GetText("FirstName"),
            LastName = _row.GetText("LastName"),
            Username = _row.GetText("Username"),
            Email = _row.GetText("Email"),
            PasswordHash = _row.GetText("PasswordHash"),
            MustChangePassword = _row.GetBool("MustChangePassword"),
            Role = _row.GetText("Role"),
            Status = _row.GetText("Status"),
            LockoutEndUtc = _row.GetNullableUtc("LockoutEndUtc"),
            PermissionVersion = _row.GetInt("PermissionVersion"),
            ManagerName = _row.GetText("ManagerName"),
            CanRequestCancellation = _row.GetBool("CanRequestCancellation")
        };

        /// <summary>Hash verified against unknown usernames so response time does not reveal whether the account exists.</summary>
        private string DummyHash()
        {
            if (_dummyHash == null)
            {
                lock (_dummyHashLock)
                {
                    _dummyHash ??= SecurityHash.HashPassword("dummy-password-for-timing-only", _authSettings.PasswordHashIterations);
                }
            }
            return _dummyHash;
        }

        // The where clause is always one of the fixed strings below, never user input.
        /// <summary>One sales user (not deleted) for sign-in, with their manager's name, or null.</summary>
        private async Task<SalesUser> QueryUserAsync(string _where, SqlParameter _parameter, CancellationToken _ct)
        {
            StringBuilder _sqlQuery = new StringBuilder();
            _sqlQuery.Append(" SELECT TOP 1 u.Id, u.PublicId, u.FirstName, u.LastName, u.Username, u.Email, u.PasswordHash, u.MustChangePassword, ");
            _sqlQuery.Append("        u.Role, u.Status, u.LockoutEndUtc, u.PermissionVersion, ");
            _sqlQuery.Append("        CASE WHEN m.Id IS NULL THEN NULL ELSE CONCAT(m.FirstName, N' ', m.LastName) END AS ManagerName, ");
            _sqlQuery.Append("        u.CanRequestCancellation ");
            _sqlQuery.Append(" FROM dbo.SalesUsers u ");
            _sqlQuery.Append(" LEFT JOIN dbo.SalesUsers m ON m.Id = u.ManagerId ");
            _sqlQuery.Append(" WHERE u.IsDeleted = 0 AND " + _where);

            (IFunctionReturn _functionReturn, DataTable _dataTable) = await _databaseFunctions.ExecuteSelectDataTableAsync(_sqlQuery.ToString(), new[] { _parameter }, "F:Auth:QueryUser", _ct);
            EnsureRead(_functionReturn);
            DataRow _row = _dataTable.FirstRow();
            return _row == null ? null : MapUser(_row);
        }

        private Task<SalesUser> GetUserByLoginAsync(string _identifier, CancellationToken _ct) => QueryUserAsync("(u.Username = @i OR u.Email = @i)", P("@i", _identifier), _ct);
        private Task<SalesUser> GetUserByPublicIdAsync(Guid _publicId, CancellationToken _ct) => QueryUserAsync("u.PublicId = @p", P("@p", _publicId), _ct);
        private Task<SalesUser> GetUserByIdAsync(long _id, CancellationToken _ct) => QueryUserAsync("u.Id = @id", P("@id", _id), _ct);

        private async Task RecordAttemptAsync(long? _userId, string _username, bool _isSuccess, string _reason, string _ip, string _userAgent, CancellationToken _ct)
        {
            try
            {
                (IFunctionReturn _functionReturn, long _) = await _databaseFunctions.ExecuteInsertAsync(
                    "INSERT dbo.SalesUserLoginHistories (SalesUserId, UsernameAttempted, IsSuccess, FailureReason, IpAddress, UserAgent) VALUES (@u, @name, @ok, @reason, @ip, @ua)",
                    new[] { P("@u", _userId), P("@name", Truncate(_username, 256)), P("@ok", _isSuccess), P("@reason", _reason), P("@ip", Truncate(_ip, 45)), P("@ua", Truncate(_userAgent, 500)) },
                    "F:Auth:RecordAttempt", null, _ct);
                if (!_functionReturn.Status) _loggerFunctions.Error("F:Auth:RecordAttempt", "Login history write failed: " + string.Join("; ", _functionReturn.Message));
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error("F:Auth:RecordAttempt", "Login history write failed: " + ex.Message, ex);
            }
        }

        /// <summary>Audit row for the sales user's own actions (ActorUserId is NULL: it points at admin users only).</summary>
        private async Task AuditAsync(string _action, SalesUser _user, string _ip, CancellationToken _ct)
        {
            try
            {
                await _databaseFunctions.ExecuteInsertAsync(
                    "INSERT dbo.AuditLogs (ActorUserId, Action, EntityType, EntityId, NewValues, IpAddress) VALUES (NULL, @a, 'SalesUser', @e, @n, @ip)",
                    new[] { P("@a", _action), P("@e", _user.PublicId.ToString()), P("@n", JsonSerializer.Serialize(new { By = "self", _user.Username })), P("@ip", Truncate(_ip, 45)) },
                    "F:Auth:Audit", null, _ct);
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error("F:Auth:Audit", "Audit write failed: " + ex.Message, ex);
            }
        }

        private async Task<(string raw, DateTime expires)> CreateRefreshTokenAsync(long _userId, string _ip, string _userAgent, CancellationToken _ct)
        {
            string _raw = TokenGenerator.CreateSecureToken();
            DateTime _expires = DateTime.UtcNow.AddDays(_jwtIssuerOptions.RefreshTokenDays);
            EnsureOk(await _databaseFunctions.ExecuteInsertAsync(
                "INSERT dbo.SalesUserRefreshTokens (SalesUserId, TokenHash, FamilyId, ExpiresAtUtc, CreatedByIp, UserAgent) VALUES (@u, @h, @f, @exp, @ip, @ua)",
                new[] { P("@u", _userId), P("@h", TokenGenerator.Hash(_raw)), P("@f", Guid.NewGuid()), Dt("@exp", _expires), P("@ip", Truncate(_ip, 45)), P("@ua", Truncate(_userAgent, 500)) },
                "F:Auth:CreateRefreshToken", null, _ct));
            return (_raw, _expires);
        }

        private async Task RevokeFamilyAsync(Guid _familyId, string _reason, CancellationToken _ct)
        {
            EnsureOk(await _databaseFunctions.ExecuteUpdateAsync(
                "UPDATE dbo.SalesUserRefreshTokens SET RevokedAtUtc = @now, RevokedReason = @r WHERE FamilyId = @f AND RevokedAtUtc IS NULL",
                new[] { Dt("@now", DateTime.UtcNow), P("@r", _reason), P("@f", _familyId) }, "F:Auth:RevokeFamily", null, _ct));
        }

        private static IFunctionReturn PasswordManagedElsewhere(string _methodName)
            => FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, ApplicationConstants.Auth.PasswordManagedByCompanyApi, Constants.HttpStatusCodes.BadRequest, _methodName);

        /// <summary>
        /// LoginSource = CompanyApi: logs in to i2k2 with what the person typed. ok = i2k2 accepted it and its account is this
        /// Sage user's (same email). failure = i2k2 could not be asked (not set up / not answering): returned as is.
        /// </summary>
        private async Task<(bool ok, CompanyApiLogin login, IFunctionReturn failure)> CheckWithCompanyApiAsync(SalesUser _user, string _identifier,
            string _password, string _ipAddress, string _userAgent, string _methodName, CancellationToken _ct)
        {
            #region Local Variables
            bool _ok = false;
            CompanyApiLogin _login = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            #endregion

            if (!_companyApi.CanLogIn)
            {
                _ok = false;
                _login = null;
                _functionReturn = FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, ApplicationConstants.Auth.CompanyApiNotSetUp, "503", _methodName);
            }
            else
            {
                try
                {
                    _login = await _companyApi.LoginAsAsync(_identifier, _password, _ct);
                    if (_login.Email.Length > 0 && !string.Equals(_login.Email, _user.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        _loggerFunctions.Warning(_methodName, $"i2k2 user {_login.UserId} signed in, but its email is not sales user {_user.Id}'s email.");
                        _ok = false;
                        _login = null;
                        _functionReturn = null;
                    }
                    else
                    {
                        _ok = true;
                        _functionReturn = null;
                    }
                }
                catch (CompanyApiException ex) when (ex.ResponseCode.HasValue && ex.ResponseCode != 1)
                {
                    _ok = false;
                    _login = null;
                    _functionReturn = null; // i2k2 refused: wrong email or password
                }
                catch (CompanyApiException ex)
                {
                    _loggerFunctions.Error(_methodName, "i2k2 login failed: " + ex.Message, ex);
                    await RecordAttemptAsync(_user.Id, _identifier, false, "CompanyApiDown", _ipAddress, _userAgent, _ct);
                    _ok = false;
                    _login = null;
                    _functionReturn = FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, ApplicationConstants.Auth.CompanyApiUnavailable, "503", _methodName);
                }
            }

            return (_ok, _login, _functionReturn);
        }

        /// <summary>
        /// Sign-in through i2k2: saves i2k2's user id on the sales user and brings the name, role and manager in line with
        /// i2k2's login answer (usp_SalesUser_SyncI2k2; the old values go to the audit log). True when the record changed.
        /// Never stops the sign-in: a failure is logged and the record stays as it was.
        /// </summary>
        private async Task<bool> SyncWithI2k2Async(SalesUser _user, CompanyApiLogin _login, string _ipAddress, string _methodName, CancellationToken _ct)
        {
            if (!long.TryParse(_login.UserId, out long _i2k2UserId) || _i2k2UserId <= 0) return false;
            long.TryParse(_login.ManagerId, out long _managerI2k2Id);
            try
            {
                (IFunctionReturn _sync, System.Data.DataTable _table) = await _databaseFunctions.ExecuteProcedureDataTableAsync(SP.SalesUserSyncI2k2, new[]
                {
                    P("@SalesUserId", _user.Id), P("@I2k2UserId", _i2k2UserId), P("@Name", string.IsNullOrWhiteSpace(_login.Name) ? null : _login.Name.Trim()),
                    P("@IsManager", _login.IsManager), P("@ManagerI2k2Id", _managerI2k2Id), P("@IpAddress", Truncate(_ipAddress, 45))
                }, _methodName, _ct);
                if (!_sync.Status || _table.Rows.Count == 0)
                {
                    _loggerFunctions.Warning(_methodName, $"Sales user {_user.Id} was not brought in line with i2k2 user {_i2k2UserId}.");
                    return false;
                }
                string _notes = _table.Rows[0].GetText("Notes");
                if (!string.IsNullOrEmpty(_notes)) _loggerFunctions.Warning(_methodName, $"Sales user {_user.Id}, i2k2 user {_i2k2UserId}: {_notes}");
                return _table.Rows[0].GetBool("Changed");
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, $"Sales user {_user.Id} not brought in line with i2k2: {ex.Message}", ex);
                return false;
            }
        }

        private static CurrentSalesUserResponse ToResponse(SalesUser _user, bool _usesCompanyApi) => new CurrentSalesUserResponse
        {
            Id = _user.PublicId,
            Username = _user.Username,
            Email = _user.Email,
            FirstName = _user.FirstName,
            LastName = _user.LastName,
            Role = _user.Role,
            IsManager = _user.Role == ApplicationDatabaseConstants.SalesRoles.SalesManager,
            ManagerName = _user.ManagerName,
            MustChangePassword = _user.MustChangePassword && !_usesCompanyApi, // with i2k2 the password is changed there
            CanRequestCancellation = _user.CanRequestCancellation && _user.Role == ApplicationDatabaseConstants.SalesRoles.SalesPerson
        };

        private AuthResult BuildAuthResult(SalesUser _user, string _rawRefresh, DateTime _refreshExpires, bool _usesCompanyApi)
        {
            (string _accessToken, int _expiresIn) = _tokenFunctions.CreateAccessToken(_user);
            return new AuthResult
            {
                RefreshToken = _rawRefresh,
                RefreshTokenExpiresAtUtc = _refreshExpires,
                Response = new LoginResponse { AccessToken = _accessToken, ExpiresIn = _expiresIn, User = ToResponse(_user, _usesCompanyApi) }
            };
        }

        #endregion

        public async Task<(AuthResult authResult, IFunctionReturn functionReturn)> LoginAsync(HttpLoginPostParams _params, string _ipAddress, string _userAgent, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Auth:Login";
            AuthResult _authResult = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            string _identifier = null;
            string _password = null;
            DateTime _now = default;
            SalesUser _user = null;
            CompanyApiLogin _companyLogin = null;
            bool _passwordOk = false;
            bool _ok = false;
            CompanyApiLogin _login = null;
            IFunctionReturn _failure = null;
            bool _rehash = false;
            string _raw = null;
            DateTime _expires = default;
            bool _isDone = false;
            #endregion

            try
            {
                _identifier = (_params?.Username ?? string.Empty).Trim();
                _password = _params?.Password ?? string.Empty;
                if (_identifier.Length == 0 || _password.Length == 0)
                {
                    _authResult = null;
                    _functionReturn = FunctionReturn.Fail(Constants.ReturnMessageTypes.ValidationError, "Username and password are required.", Constants.HttpStatusCodes.BadRequest, _methodName);
                }
                else
                {
                    _now = DateTime.UtcNow;
                    _user = await GetUserByLoginAsync(_identifier, _ct);

                    if (_user == null)
                    {
                        SecurityHash.VerifyHashedPassword(DummyHash(), _password); // equalize timing
                        await RecordAttemptAsync(null, _identifier, false, "UnknownUser", _ipAddress, _userAgent, _ct);
                        _authResult = null;
                        _functionReturn = Unauthorized(ApplicationConstants.Auth.InvalidCredentials, _methodName);
                    }
                    else if (_user.Status != ApplicationDatabaseConstants.Status.Active)
                    {
                        SecurityHash.VerifyHashedPassword(DummyHash(), _password);
                        await RecordAttemptAsync(_user.Id, _identifier, false, _user.Status, _ipAddress, _userAgent, _ct);
                        _authResult = null;
                        _functionReturn = Unauthorized(ApplicationConstants.Auth.InvalidCredentials, _methodName);
                    }
                    else if (_user.LockoutEndUtc.HasValue && _user.LockoutEndUtc.Value > _now)
                    {
                        // The password is not checked while locked, so a lock cannot be used to keep guessing.
                        await RecordAttemptAsync(_user.Id, _identifier, false, "Locked", _ipAddress, _userAgent, _ct);
                        _authResult = null;
                        _functionReturn = FunctionReturn.Fail(Constants.ReturnMessageTypes.AppError, ApplicationConstants.Auth.AccountLocked, Constants.HttpStatusCodes.TooManyRequests, _methodName);
                    }
                    else
                    {
                        // AuthSettings:LoginSource: the password is checked by i2k2, or against Sage's own hash.
                        _companyLogin = null;
                        if (await _loginSource.UsesCompanyApiAsync(_ct))
                        {
                            (_ok, _login, _failure) = await CheckWithCompanyApiAsync(_user, _identifier, _password, _ipAddress, _userAgent, _methodName, _ct);
                            if (_failure != null)
                            {
                                _authResult = null;
                                _functionReturn = _failure;
                                _isDone = true;
                            }
                            else
                            {
                                _passwordOk = _ok;
                                _companyLogin = _login;
                            }
                        }
                        else
                        {
                            _passwordOk = SecurityHash.VerifyHashedPassword(_user.PasswordHash, _password);
                        }

                        if (_isDone == false)
                        {
                            if (!_passwordOk)
                            {
                                EnsureOk(await _databaseFunctions.ExecuteProcedureWriteAsync(SP.SalesUserRecordLogin, new[]
                                {
                                    P("@SalesUserId", _user.Id), P("@IsSuccess", false), Dt("@NowUtc", _now),
                                    P("@MaxFailedAttempts", _authSettings.MaxFailedLoginAttempts), Dt("@LockoutEndUtc", _now.AddMinutes(_authSettings.LockoutMinutes))
                                }, _methodName, null, _ct));
                                await RecordAttemptAsync(_user.Id, _identifier, false, "BadPassword", _ipAddress, _userAgent, _ct);
                                _authResult = null;
                                _functionReturn = Unauthorized(ApplicationConstants.Auth.InvalidCredentials, _methodName);
                            }
                            else
                            {
                                _rehash = _companyLogin == null && SecurityHash.NeedsRehash(_user.PasswordHash, _authSettings.PasswordHashIterations);
                                EnsureOk(await _databaseFunctions.ExecuteProcedureWriteAsync(SP.SalesUserRecordLogin, new[]
                                {
                                    P("@SalesUserId", _user.Id), P("@IsSuccess", true), Dt("@NowUtc", _now),
                                    P("@NewPasswordHash", _rehash ? SecurityHash.HashPassword(_password, _authSettings.PasswordHashIterations) : null)
                                }, _methodName, null, _ct));

                                // i2k2's user id, name, role and manager saved on the sales user; the token then carries the new role.
                                if (_companyLogin != null && await SyncWithI2k2Async(_user, _companyLogin, _ipAddress, _methodName, _ct))
                                    _user = await GetUserByIdAsync(_user.Id, _ct) ?? _user;

                                (_raw, _expires) = await CreateRefreshTokenAsync(_user.Id, _ipAddress, _userAgent, _ct);
                                // The i2k2 login_token stays on this server (memory) for the company APIs; it is never sent to the browser.
                                if (_companyLogin != null) _companyApiLogins.Set(_user.Id, _companyLogin);
                                await RecordAttemptAsync(_user.Id, _identifier, true, null, _ipAddress, _userAgent, _ct);
                                _authResult = BuildAuthResult(_user, _raw, _expires, await _loginSource.UsesCompanyApiAsync(_ct));
                                _functionReturn = new FunctionReturn { MethodName = _methodName };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _authResult = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_authResult, _functionReturn);
        }

        public async Task<(AuthResult authResult, IFunctionReturn functionReturn)> RefreshAsync(string _rawRefreshToken, string _ipAddress, string _userAgent, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Auth:Refresh";
            AuthResult _authResult = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            IFunctionReturn _tokenRead = null;
            DataTable _tokenTable = null;
            DataRow _tokenRow = null;
            (long Id, long UserId, Guid FamilyId, DateTime Expires, bool Revoked) _token = default;
            SalesUser _user = null;
            string _newRaw = null;
            DateTime _newExpires = default;
            bool _isDone = false;
            #endregion

            try
            {
                if (string.IsNullOrWhiteSpace(_rawRefreshToken))
                {
                    _authResult = null;
                    _functionReturn = Unauthorized(ApplicationConstants.Auth.InvalidRefreshToken, _methodName);
                }
                else
                {
                    (_tokenRead, _tokenTable) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                        " SELECT Id, SalesUserId, FamilyId, ExpiresAtUtc, RevokedAtUtc FROM dbo.SalesUserRefreshTokens WHERE TokenHash = @h ",
                        new[] { P("@h", TokenGenerator.Hash(_rawRefreshToken)) }, _methodName, _ct);
                    EnsureRead(_tokenRead);
                    _tokenRow = _tokenTable.FirstRow();
                    _token = _tokenRow == null
                        ? (Id: 0L, UserId: 0L, FamilyId: Guid.Empty, Expires: DateTime.MinValue, Revoked: false)
                        : (Id: _tokenRow.GetLong("Id"), UserId: _tokenRow.GetLong("SalesUserId"), FamilyId: _tokenRow.GetGuid("FamilyId"),
                           Expires: _tokenRow.GetUtc("ExpiresAtUtc"), Revoked: _tokenRow.GetNullableUtc("RevokedAtUtc").HasValue);

                    if (_token.Id == 0)
                    {
                        _authResult = null;
                        _functionReturn = Unauthorized(ApplicationConstants.Auth.InvalidRefreshToken, _methodName);
                    }
                    else if (_token.Revoked)
                    {
                        // A rotated/revoked token is being replayed: assume theft and end the whole family.
                        await RevokeFamilyAsync(_token.FamilyId, "reuse_detected", _ct);
                        _loggerFunctions.Warning(_methodName, $"Refresh token reuse detected for sales user id {_token.UserId}; family revoked.");
                        _authResult = null;
                        _functionReturn = Unauthorized(ApplicationConstants.Auth.InvalidRefreshToken, _methodName);
                    }
                    else if (_token.Expires <= DateTime.UtcNow)
                    {
                        _authResult = null;
                        _functionReturn = Unauthorized(ApplicationConstants.Auth.InvalidRefreshToken, _methodName);
                    }
                    else
                    {
                        _user = await GetUserByIdAsync(_token.UserId, _ct);
                        if (_user == null || _user.Status != ApplicationDatabaseConstants.Status.Active)
                        {
                            await RevokeFamilyAsync(_token.FamilyId, "user_inactive", _ct);
                            _authResult = null;
                            _functionReturn = Unauthorized(ApplicationConstants.Auth.InvalidRefreshToken, _methodName);
                        }
                        else
                        {
                            _newRaw = TokenGenerator.CreateSecureToken();
                            _newExpires = DateTime.UtcNow.AddDays(_jwtIssuerOptions.RefreshTokenDays);
                            try
                            {
                                await _databaseFunctions.ExecuteProcedureScalarAsync<long>(SP.SalesUserRefreshTokenRotate, new[]
                                {
                                    P("@OldTokenId", _token.Id), P("@SalesUserId", _user.Id), P("@TokenHash", TokenGenerator.Hash(_newRaw)), P("@FamilyId", _token.FamilyId),
                                    Dt("@ExpiresAtUtc", _newExpires), Dt("@NowUtc", DateTime.UtcNow), P("@CreatedByIp", Truncate(_ipAddress, 45)), P("@UserAgent", Truncate(_userAgent, 500))
                                }, _ct);
                            }
                            catch (DatabaseException ex) when (ex.SqlErrorNumber == SqlErrorTokenAlreadyUsed)
                            {
                                _authResult = null;
                                _functionReturn = Unauthorized(ApplicationConstants.Auth.InvalidRefreshToken, _methodName); // lost a race with a concurrent refresh
                                _isDone = true;
                            }
                            if (_isDone == false)
                            {
                                _authResult = BuildAuthResult(_user, _newRaw, _newExpires, await _loginSource.UsesCompanyApiAsync(_ct));
                                _functionReturn = new FunctionReturn { MethodName = _methodName };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _authResult = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_authResult, _functionReturn);
        }

        public async Task<IFunctionReturn> LogoutAsync(string _rawRefreshToken, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Auth:Logout";
            IFunctionReturn _functionReturn = new FunctionReturn();
            IFunctionReturn _read = null;
            DataTable _table = null;
            DataRow _row = null;
            #endregion

            try
            {
                if (!string.IsNullOrWhiteSpace(_rawRefreshToken))
                {
                    (_read, _table) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                        "SELECT FamilyId, SalesUserId FROM dbo.SalesUserRefreshTokens WHERE TokenHash = @h",
                        new[] { P("@h", TokenGenerator.Hash(_rawRefreshToken)) }, _methodName, _ct);
                    EnsureRead(_read);
                    _row = _table.FirstRow();
                    if (_row != null)
                    {
                        await RevokeFamilyAsync(_row.GetGuid("FamilyId"), "logout", _ct);
                        _companyApiLogins.Remove(_row.GetLong("SalesUserId")); // the i2k2 login ends with the Sage one
                    }
                }
                _functionReturn = CommonFunctions.AppSuccess(ApplicationConstants.Auth.LoggedOut, _methodName);
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return _functionReturn;
        }

        public async Task<IFunctionReturn> ChangePasswordAsync(Guid _userPublicId, HttpChangePasswordPostParams _params, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Auth:ChangePassword";
            IFunctionReturn _functionReturn = new FunctionReturn();
            List<string> _errors = null;
            SalesUser _user = null;
            #endregion

            try
            {
                if (await _loginSource.UsesCompanyApiAsync(_ct))
                {
                    _functionReturn = PasswordManagedElsewhere(_methodName);
                }
                else
                {
                    _errors = new List<string>(ValidationFunctions.CheckPasswordStrength(_params?.NewPassword));
                    if (_params?.NewPassword != _params?.ConfirmPassword) _errors.Add(ApplicationConstants.Auth.PasswordMismatch);
                    if (_errors.Count > 0)
                    {
                        _functionReturn = new FunctionReturn { Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = _errors, HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName };
                    }
                    else
                    {
                        _user = await GetUserByPublicIdAsync(_userPublicId, _ct);
                        if (_user == null || _user.Status != ApplicationDatabaseConstants.Status.Active)
                        {
                            _functionReturn = Unauthorized(Constants.TokenMessages.UnAuthorizedAccess, _methodName);
                        }
                        else if (!SecurityHash.VerifyHashedPassword(_user.PasswordHash, _params.CurrentPassword ?? string.Empty))
                        {
                            _functionReturn = CommonFunctions.AppError(ApplicationConstants.Auth.CurrentPasswordIncorrect, _methodName);
                        }
                        else if (_params.CurrentPassword == _params.NewPassword)
                        {
                            _functionReturn = CommonFunctions.AppError(ApplicationConstants.Auth.NewPasswordSameAsCurrent, _methodName);
                        }
                        else
                        {
                            EnsureOk(await _databaseFunctions.ExecuteProcedureWriteAsync(SP.SalesUserChangeOwnPassword, new[]
                            {
                                P("@SalesUserId", _user.Id), P("@PasswordHash", SecurityHash.HashPassword(_params.NewPassword, _authSettings.PasswordHashIterations)), Dt("@NowUtc", DateTime.UtcNow)
                            }, _methodName, null, _ct));
                            await AuditAsync("PasswordChange", _user, _ipAddress, _ct);
                            _functionReturn = CommonFunctions.AppSuccess(ApplicationConstants.Auth.PasswordChanged, _methodName);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return _functionReturn;
        }

        public async Task<IFunctionReturn> ForgotPasswordAsync(string _email, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Auth:ForgotPassword";
            IFunctionReturn _functionReturn = new FunctionReturn();
            string _normalized = null;
            SalesUser _user = null;
            string _raw = null;
            DateTime _now = default;
            DateTime _expires = default;
            #endregion

            try
            {
                if (await _loginSource.UsesCompanyApiAsync(_ct))
                {
                    _functionReturn = PasswordManagedElsewhere(_methodName);
                }
                else
                {
                    _normalized = (_email ?? string.Empty).Trim();
                    if (ValidationFunctions.IsValidEmail(_normalized))
                    {
                        _user = await QueryUserAsync("u.Email = @e", P("@e", _normalized), _ct);
                        if (_user != null && _user.Status == ApplicationDatabaseConstants.Status.Active)
                        {
                            _raw = TokenGenerator.CreateSecureToken();
                            _now = DateTime.UtcNow;
                            _expires = _now.AddMinutes(_authSettings.PasswordResetMinutes);
                            // Older links stop working; only the newest one is valid.
                            EnsureOk(await _databaseFunctions.ExecuteProcedureWriteAsync(SP.SalesUserPasswordResetTokenCreate, new[]
                            {
                                P("@SalesUserId", _user.Id), P("@TokenHash", TokenGenerator.Hash(_raw)), Dt("@ExpiresAtUtc", _expires), Dt("@NowUtc", _now),
                                P("@RequestedIp", Truncate(_ipAddress, 45))
                            }, _methodName, null, _ct));
                            await _passwordResetNotifier.SendAsync(_user.Email, _user.FirstName, _raw, _expires, _ct);
                            await AuditAsync("PasswordResetRequested", _user, _ipAddress, _ct);
                        }
                    }
                    // Same answer whether or not the account exists (no account enumeration).
                    _functionReturn = CommonFunctions.AppSuccess(ApplicationConstants.Auth.ForgotPasswordGeneric, _methodName);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return _functionReturn;
        }

        public async Task<IFunctionReturn> ResetPasswordAsync(HttpResetPasswordPostParams _params, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Auth:ResetPassword";
            IFunctionReturn _functionReturn = new FunctionReturn();
            List<string> _errors = null;
            IFunctionReturn _write = null;
            long _userId = 0;
            SalesUser _user = null;
            #endregion

            try
            {
                if (await _loginSource.UsesCompanyApiAsync(_ct))
                {
                    _functionReturn = PasswordManagedElsewhere(_methodName);
                }
                else
                {
                    _errors = new List<string>(ValidationFunctions.CheckPasswordStrength(_params?.NewPassword));
                    if (_params?.NewPassword != _params?.ConfirmPassword) _errors.Add(ApplicationConstants.Auth.PasswordMismatch);
                    if (_errors.Count > 0)
                    {
                        _functionReturn = new FunctionReturn { Status = false, MessageType = Constants.ReturnMessageTypes.ValidationError, Message = _errors, HttpStatusCode = Constants.HttpStatusCodes.BadRequest, MethodName = _methodName };
                    }
                    else if (string.IsNullOrWhiteSpace(_params.Token))
                    {
                        _functionReturn = CommonFunctions.AppError(ApplicationConstants.Auth.InvalidResetToken, _methodName);
                    }
                    else
                    {
                        // Checks the link, uses it up and sets the password in one transaction (0 = invalid, expired or already used).
                        (_write, _userId) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.SalesUserResetPasswordWithToken, new[]
                        {
                            P("@TokenHash", TokenGenerator.Hash(_params.Token.Trim())),
                            P("@PasswordHash", SecurityHash.HashPassword(_params.NewPassword, _authSettings.PasswordHashIterations)),
                            Dt("@NowUtc", DateTime.UtcNow)
                        }, _methodName, null, _ct);
                        EnsureOk((_write, _userId));
                        if (_userId == 0)
                        {
                            _functionReturn = CommonFunctions.AppError(ApplicationConstants.Auth.InvalidResetToken, _methodName);
                        }
                        else
                        {
                            _user = await GetUserByIdAsync(_userId, _ct);
                            if (_user != null) await AuditAsync("PasswordReset", _user, _ipAddress, _ct);
                            _functionReturn = CommonFunctions.AppSuccess(ApplicationConstants.Auth.PasswordResetDone, _methodName);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return _functionReturn;
        }

        public async Task<(CurrentSalesUserResponse currentUser, IFunctionReturn functionReturn)> GetCurrentUserAsync(Guid _userPublicId, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:Auth:GetCurrentUser";
            CurrentSalesUserResponse _currentUser = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            SalesUser _user = null;
            #endregion

            try
            {
                _user = await GetUserByPublicIdAsync(_userPublicId, _ct);
                if (_user == null || _user.Status != ApplicationDatabaseConstants.Status.Active)
                {
                    _currentUser = null;
                    _functionReturn = Unauthorized(Constants.TokenMessages.UnAuthorizedAccess, _methodName);
                }
                else
                {
                    _currentUser = ToResponse(_user, await _loginSource.UsesCompanyApiAsync(_ct));
                    _functionReturn = new FunctionReturn { MethodName = _methodName };
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _currentUser = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_currentUser, _functionReturn);
        }

        public async Task<bool> IsAccessTokenUserValidAsync(Guid _userPublicId, int _permissionVersion, CancellationToken _ct = default)
        {
            int _count = await _databaseFunctions.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.SalesUsers WHERE PublicId = @p AND IsDeleted = 0 AND Status = 'Active' AND PermissionVersion = @pv",
                new[] { P("@p", _userPublicId), P("@pv", _permissionVersion) }, _ct);
            return _count == 1;
        }
    }
}
