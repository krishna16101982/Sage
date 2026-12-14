using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text.Json;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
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
    /// Product Catalog (DDL 037): a product's Module / Solutions (only chosen and shown on orders; the plans stay the
    /// product's) and the logos printed on the order form PDF / Word, for a product or a module (the module's wins).
    /// Logos are PNG files of at most 1 MB, saved in the logo folder (appsettings OrderFormPdf:LogoPath, the same folder
    /// the User API prints them from) as product-{Id}.png / module-{Id}.png; the database keeps that path (DDL 044).
    /// </summary>
    public class ProductModuleFunctions : IProductModuleFunctions
    {
        public const int MaxLogoBytes = 1024 * 1024;
        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly IAuditFunctions _auditFunctions;
        /// <summary>The logo folder, absolute.</summary>
        private readonly string _logoFolder;

        public ProductModuleFunctions(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, IAuditFunctions __auditFunctions,
            IConfiguration __configuration, IWebHostEnvironment __env)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            _auditFunctions = __auditFunctions;
            string _path = __configuration["OrderFormPdf:LogoPath"] ?? "../../../storage/assets/logos";
            _logoFolder = Path.IsPathRooted(_path) ? _path : Path.GetFullPath(Path.Combine(__env.ContentRootPath, _path));
        }

        /// <summary>The absolute file of a stored logo path, or null when the path would leave the logo folder.</summary>
        private string LogoFile(string _relative)
        {
            if (string.IsNullOrWhiteSpace(_relative)) return null;
            string _full = Path.GetFullPath(Path.Combine(_logoFolder, _relative));
            string _root = Path.GetFullPath(_logoFolder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return _full.StartsWith(_root, StringComparison.OrdinalIgnoreCase) ? _full : null;
        }

        /// <summary>"product" or "module": the table that holds the logo (fixed names, never from input).</summary>
        private static (string Table, ApplicationEnumeration.ObjectType Type, string NotFound) Owner(bool _module)
            => _module ? ("dbo.ProductModules", ApplicationEnumeration.ObjectType.ProductModule, "Module not found")
                       : ("dbo.Products", ApplicationEnumeration.ObjectType.Product, ApplicationConstants.ValidationMessages.ProductNotFound);

        private async Task<ProductModuleDto> GetModuleAsync(long _id, CancellationToken _ct)
        {
            (IFunctionReturn _fr, DataTable _dt) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                ProductFunctions.ModuleColumns + " WHERE Id = @id ", new[] { P("@id", _id) }, "F:ProductModule:Read", _ct);
            EnsureRead(_fr);
            DataRow _row = _dt.FirstRow();
            return _row == null ? null : ProductFunctions.MapModule(_row);
        }

        /// <summary>The order form sections a product may word its own way: key, Settings key, label (fixed, never from input).</summary>
        private static readonly (string Key, string Setting, string Label)[] WordingSections =
        {
            ("signReturnLine", "OrderForm.SignReturnLine", "Sign-and-return line"),
            ("signReturnInstruction", "OrderForm.SignReturnInstruction", "Sign-and-return instruction"),
            ("orderNotes", "OrderForm.OrderNotes", "Order notes"),
            ("freeMonthNote", "OrderForm.FreeMonthNote", "Free-month note ({freeMonths} = number of free months)"),
            ("taxInformation", "OrderForm.TaxInformation", "Tax information ({gstPercent} = GST %)"),
            ("signatureClauses", "OrderForm.SignatureClauses", "Authorized signature clauses (one per line)"),
            ("footer", "OrderForm.Footer", "Footer (one line per row)")
        };
        private const int MaxWordingLength = 4000;

        public async Task<(List<ProductWordingSection> sections, IFunctionReturn functionReturn)> GetWordingAsync(long _productId, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:ProductWording:Get";
            List<ProductWordingSection> _sections = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            IFunctionReturn _fr = null;
            DataTable _dt = null;
            DataRow _row = null;
            Dictionary<string, string> _own = null;
            IFunctionReturn _sr = null;
            DataTable _settings = null;
            Dictionary<string, string> _standard = null;
            #endregion

            try
            {
                (_fr, _dt) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                    " SELECT OrderWording FROM dbo.Products WHERE Id = @id; ", new[] { P("@id", _productId) }, _methodName, _ct);
                if (_fr.Status == false)
                {
                    _sections = null;
                    _functionReturn = _fr;
                }
                else
                {
                    _row = _dt.FirstRow();
                    if (_row == null)
                    {
                        _sections = null;
                        _functionReturn = ApplicationCommonFunctions.NotFound(ApplicationConstants.ValidationMessages.ProductNotFound, _methodName);
                    }
                    else
                    {
                        _own = ReadWording(_row.GetText("OrderWording"));

                        (_sr, _settings) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                            " SELECT SettingKey, SettingValue FROM dbo.Settings WHERE SettingKey LIKE 'OrderForm.%' ", null, _methodName, _ct);
                        if (_sr.Status == false)
                        {
                            _sections = null;
                            _functionReturn = _sr;
                        }
                        else
                        {
                            _standard = _settings.Rows.Cast<DataRow>().ToDictionary(r => r.GetText("SettingKey"), r => r.GetText("SettingValue"));

                            _sections = WordingSections.Select(s => new ProductWordingSection
                            {
                                Key = s.Key, Label = s.Label,
                                Value = _own.TryGetValue(s.Key, out string _v) ? _v : null,
                                Standard = _standard.TryGetValue(s.Setting, out string _std) ? _std : null
                            }).ToList();
                            _functionReturn = new FunctionReturn { MethodName = _methodName };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _sections = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_sections, _functionReturn);
        }

        public async Task<(List<ProductWordingSection> sections, IFunctionReturn functionReturn)> SaveWordingAsync(long _productId, HttpProductWordingParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:ProductWording:Save";
            List<ProductWordingSection> _sections = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            Dictionary<string, string> _values = null;
            IFunctionReturn _before = null;
            List<ProductWordingSection> _old = null;
            int _rows = 0;
            IFunctionReturn _after = null;
            bool _isDone = false;
            #endregion

            try
            {
                _values = new Dictionary<string, string>();
                foreach (var _section in WordingSections)
                {
                    string _text = null;
                    if (_params?.Values != null && _params.Values.TryGetValue(_section.Key, out string _raw))
                        _text = Clean(_raw?.Replace("\r\n", "\n"));
                    if (string.IsNullOrWhiteSpace(_text)) continue;
                    if (_text.Length > MaxWordingLength)
                    {
                        _sections = null;
                        _functionReturn = ApplicationCommonFunctions.BadRequest($"{_section.Label.Split(" (")[0]} must be {MaxWordingLength} characters or fewer.", _methodName);
                        _isDone = true;
                        break;
                    }
                    _values[_section.Key] = _text;
                }

                if (_isDone == false)
                {
                    (_before, _old) = await GetWordingAsync(_productId, _ct) switch { var r => (r.functionReturn, r.sections) };
                    if (_before.Status == false)
                    {
                        _sections = null;
                        _functionReturn = _before;
                    }
                    else
                    {
                        _rows = await _databaseFunctions.ExecuteNonQueryAsync(
                            " UPDATE dbo.Products SET OrderWording = @w, UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @actor WHERE Id = @id ",
                            new[] { P("@w", _values.Count == 0 ? null : JsonSerializer.Serialize(_values)), P("@actor", _actorUserId), P("@id", _productId) }, _ct);
                        if (_rows == 0)
                        {
                            _sections = null;
                            _functionReturn = ApplicationCommonFunctions.NotFound(ApplicationConstants.ValidationMessages.ProductNotFound, _methodName);
                        }
                        else
                        {
                            await _auditFunctions.LogAsync(_actorUserId, ApplicationEnumeration.AuditAction.Update.ToString(), ApplicationEnumeration.ObjectType.Product.ToString(), _productId.ToString(),
                                new { OrderWording = _old.Where(s => s.Value != null).ToDictionary(s => s.Key, s => s.Value) }, new { OrderWording = _values }, _ipAddress, _ct);
                            (_after, _sections) = await GetWordingAsync(_productId, _ct) switch { var r => (r.functionReturn, r.sections) };
                            if (_after.Status == false)
                            {
                                _sections = null;
                                _functionReturn = _after;
                            }
                            else
                            {
                                _functionReturn = new FunctionReturn { MethodName = _methodName, Message = { "Order form wording saved." } };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _sections = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_sections, _functionReturn);
        }

        private static Dictionary<string, string> ReadWording(string _json)
        {
            if (string.IsNullOrWhiteSpace(_json)) return new Dictionary<string, string>();
            try { return JsonSerializer.Deserialize<Dictionary<string, string>>(_json) ?? new Dictionary<string, string>(); }
            catch (JsonException) { return new Dictionary<string, string>(); }
        }

        private static object Snapshot(ProductModuleDto m) => m == null ? null : new { m.ProductId, m.Name, m.SortOrder, m.IsActive };

        public async Task<(ProductModuleDto module, IFunctionReturn functionReturn)> SaveModuleAsync(long _productId, long? _id, HttpProductModuleParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = _id.HasValue ? "F:ProductModule:Update" : "F:ProductModule:Create";
            ProductModuleDto _module = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            string _name = null;
            ProductModuleDto _before = null;
            long _savedId = 0;
            ProductModuleDto _after = null;
            ApplicationEnumeration.AuditAction _action = default;
            #endregion

            try
            {
                _name = Clean(_params?.Name);
                if (string.IsNullOrEmpty(_name))
                {
                    _module = null;
                    _functionReturn = ApplicationCommonFunctions.BadRequest("Enter the module name.", _methodName);
                }
                else if (_name.Length > 100)
                {
                    _module = null;
                    _functionReturn = ApplicationCommonFunctions.BadRequest("The module name must be 100 characters or fewer.", _methodName);
                }
                else if (_params.SortOrder < 0 || _params.SortOrder > 100000)
                {
                    _module = null;
                    _functionReturn = ApplicationCommonFunctions.BadRequest("Sort order must be from 0 to 100000.", _methodName);
                }
                else
                {
                    _before = _id.HasValue ? await GetModuleAsync(_id.Value, _ct) : null;
                    (_functionReturn, _savedId) = await _databaseFunctions.ExecuteProcedureWriteAsync(SP.ProductModuleSave, new[]
                    {
                        P("@Id", _id), P("@ProductId", _productId), P("@Name", _name), P("@SortOrder", _params.SortOrder),
                        P("@IsActive", _id.HasValue ? _params.IsActive : true), P("@ActorUserId", _actorUserId)
                    }, _methodName, null, _ct);
                    if (_functionReturn.Status == false)
                    {
                        _module = null;
                    }
                    else
                    {
                        _after = await GetModuleAsync(_savedId, _ct);
                        _action = !_id.HasValue ? ApplicationEnumeration.AuditAction.Create
                            : _before != null && _before.IsActive != _after.IsActive ? ApplicationEnumeration.AuditAction.StatusChange : ApplicationEnumeration.AuditAction.Update;
                        await _auditFunctions.LogAsync(_actorUserId, _action.ToString(), ApplicationEnumeration.ObjectType.ProductModule.ToString(), _savedId.ToString(), Snapshot(_before), Snapshot(_after), _ipAddress, _ct);
                        _module = _after;
                        _functionReturn = new FunctionReturn
                        {
                            MethodName = _methodName,
                            Message = { _id.HasValue ? "Module saved." : "Module added." },
                            HttpStatusCode = _id.HasValue ? Constants.HttpStatusCodes.Ok : Constants.HttpStatusCodes.Created
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _module = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_module, _functionReturn);
        }

        public async Task<(ProductLogoDto logo, IFunctionReturn functionReturn)> GetLogoAsync(bool _module, long _id, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:ProductLogo:Get";
            ProductLogoDto _logo = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            (string Table, ApplicationEnumeration.ObjectType Type, string NotFound) _owner = default;
            IFunctionReturn _fr = null;
            DataTable _dt = null;
            DataRow _row = null;
            string _path = null;
            byte[] _bytes = null;
            string _file = null;
            #endregion

            try
            {
                _owner = Owner(_module);
                (_fr, _dt) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                    $" SELECT Logo, LogoPath FROM {_owner.Table} WHERE Id = @id ", new[] { P("@id", _id) }, _methodName, _ct);
                if (_fr.Status == false)
                {
                    _logo = null;
                    _functionReturn = _fr;
                }
                else
                {
                    _row = _dt.FirstRow();
                    if (_row == null)
                    {
                        _logo = null;
                        _functionReturn = ApplicationCommonFunctions.NotFound(_owner.NotFound, _methodName);
                    }
                    else
                    {
                        // The file named in LogoPath; a logo uploaded before DDL 044 is still in the Logo column.
                        _path = _row.GetText("LogoPath");
                        _bytes = null;
                        if (_path != null)
                        {
                            _file = LogoFile(_path);
                            if (_file != null && File.Exists(_file)) _bytes = await File.ReadAllBytesAsync(_file, _ct);
                            else _loggerFunctions.Warning(_methodName, $"Logo file missing: {_path}");
                        }
                        else if (_row["Logo"] != DBNull.Value) _bytes = (byte[])_row["Logo"];
                        if (_bytes == null)
                        {
                            _logo = null;
                            _functionReturn = ApplicationCommonFunctions.NotFound("No logo uploaded.", _methodName);
                        }
                        else
                        {
                            _logo = new ProductLogoDto { Data = Convert.ToBase64String(_bytes), Path = _path };
                            _functionReturn = new FunctionReturn { MethodName = _methodName };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _logo = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_logo, _functionReturn);
        }

        /// <summary>Sets (_data = PNG as base64) or removes (_data null) the logo.</summary>
        public async Task<(ProductLogoDto logo, IFunctionReturn functionReturn)> SetLogoAsync(bool _module, long _id, string _data, long? _actorUserId, string _ipAddress, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = _data == null ? "F:ProductLogo:Remove" : "F:ProductLogo:Set";
            ProductLogoDto _logo = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            (string Table, ApplicationEnumeration.ObjectType Type, string NotFound) _owner = default;
            byte[] _bytes = null;
            string _base64 = null;
            int _comma = 0;
            int _width = 0;
            int _height = 0;
            IFunctionReturn _fr = null;
            DataTable _dt = null;
            DataRow _row = null;
            string _oldPath = null;
            string _newPath = null;
            string _file = null;
            string _temp = null;
            int _rows = 0;
            string _oldFile = null;
            bool _isDone = false;
            #endregion

            try
            {
                _owner = Owner(_module);
                _bytes = null;
                if (_data != null)
                {
                    _base64 = _data.Trim();
                    _comma = _base64.IndexOf(',');
                    if (_base64.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && _comma > 0) _base64 = _base64[(_comma + 1)..];
                    try
                    {
                        _bytes = Convert.FromBase64String(_base64); 
                    }
                    catch (FormatException)
                    {
                        _logo = null;
                        _functionReturn = ApplicationCommonFunctions.BadRequest("The logo file could not be read.", _methodName);
                        _isDone = true;
                    }
                    if (_isDone == false)
                    {
                        if (_bytes.Length == 0 || _bytes.Length > MaxLogoBytes)
                        {
                            _logo = null;
                            _functionReturn = ApplicationCommonFunctions.BadRequest("The logo must be a PNG file of at most 1 MB.", _methodName);
                            _isDone = true;
                        }
                        else if (_bytes.Length < 24 || !_bytes.Take(8).SequenceEqual(PngSignature))
                        {
                            _logo = null;
                            _functionReturn = ApplicationCommonFunctions.BadRequest("The logo must be a PNG file.", _methodName);
                            _isDone = true;
                        }
                        else
                        {
                            _width = (_bytes[16] << 24) | (_bytes[17] << 16) | (_bytes[18] << 8) | _bytes[19];
                            _height = (_bytes[20] << 24) | (_bytes[21] << 16) | (_bytes[22] << 8) | _bytes[23];
                            if (_width < 16 || _height < 16 || _width > 5000 || _height > 5000)
                            {
                                _logo = null;
                                _functionReturn = ApplicationCommonFunctions.BadRequest("The logo must be from 16 to 5000 pixels wide and high.", _methodName);
                                _isDone = true;
                            }
                        }
                    }
                }

                if (_isDone == false)
                {
                    (_fr, _dt) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                        $" SELECT LogoPath FROM {_owner.Table} WHERE Id = @id ", new[] { P("@id", _id) }, _methodName, _ct);
                    if (_fr.Status == false)
                    {
                        _logo = null;
                        _functionReturn = _fr;
                    }
                    else
                    {
                        _row = _dt.FirstRow();
                        if (_row == null)
                        {
                            _logo = null;
                            _functionReturn = ApplicationCommonFunctions.NotFound(_owner.NotFound, _methodName);
                        }
                        else
                        {
                            _oldPath = _row.GetText("LogoPath");

                            // The file first (written aside, then moved into place), then its path in the database.
                            _newPath = null;
                            if (_bytes != null)
                            {
                                _newPath = $"{(_module ? "module" : "product")}-{_id}.png";
                                _file = LogoFile(_newPath);
                                Directory.CreateDirectory(_logoFolder);
                                _temp = _file + "." + Guid.NewGuid().ToString("N") + ".tmp";
                                await File.WriteAllBytesAsync(_temp, _bytes, _ct);
                                File.Move(_temp, _file, overwrite: true);
                            }

                            _rows = await _databaseFunctions.ExecuteNonQueryAsync(
                                $" UPDATE {_owner.Table} SET LogoPath = @path, Logo = NULL, LogoUpdatedAtUtc = CASE WHEN @path IS NULL THEN NULL ELSE SYSUTCDATETIME() END, " +
                                "  UpdatedAtUtc = SYSUTCDATETIME(), UpdatedBy = @actor WHERE Id = @id ",
                                new[] { P("@path", _newPath), P("@actor", _actorUserId), P("@id", _id) }, _ct);
                            if (_rows == 0)
                            {
                                _logo = null;
                                _functionReturn = ApplicationCommonFunctions.NotFound(_owner.NotFound, _methodName);
                            }
                            else
                            {
                                // A removed logo (or one saved under another name) leaves no file behind.
                                if (_oldPath != null && !string.Equals(_oldPath, _newPath, StringComparison.OrdinalIgnoreCase))
                                {
                                    _oldFile = LogoFile(_oldPath);
                                    try { if (_oldFile != null && File.Exists(_oldFile)) File.Delete(_oldFile); }
                                    catch (IOException ex) { _loggerFunctions.Warning(_methodName, $"Could not delete the old logo file {_oldPath}: {ex.Message}"); }
                                }

                                await _auditFunctions.LogAsync(_actorUserId, ApplicationEnumeration.AuditAction.Update.ToString(), _owner.Type.ToString(), _id.ToString(),
                                    new { Logo = _oldPath }, new { Logo = _bytes == null ? "removed" : $"{_newPath} (PNG, {_bytes.Length} bytes)" }, _ipAddress, _ct);
                                _logo = _bytes == null ? null : new ProductLogoDto { Data = Convert.ToBase64String(_bytes), Path = _newPath };
                                _functionReturn = new FunctionReturn { MethodName = _methodName, Message = { _bytes == null ? "Logo removed." : "Logo saved." } };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _logo = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_logo, _functionReturn);
        }
    }
}
