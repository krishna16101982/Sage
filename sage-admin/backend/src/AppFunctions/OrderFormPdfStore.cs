using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using SageAdminApi.AppValidations;
using SageCommonLib.AppFunctions;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Globals;
using SageCommonLib.Models;
using SageCommonLib.Models.Interfaces;
using SageAdminApi.AppFunctions.Interfaces;
using static SageCommonLib.AppFunctions.Sql;
using SageAdminApi.Models;

namespace SageAdminApi.AppFunctions
{

    /// <summary>
    /// Reads order form PDFs from the folder the User API saves them in (appsettings OrderFormPdf:StoragePath, same
    /// value in both APIs; relative = from the content root). The Admin Panel only opens them; it never makes them.
    /// </summary>
    public class OrderFormPdfStore : IOrderFormPdfStore
    {
        private readonly ILoggerFunctions _loggerFunctions;
        private readonly IDatabaseFunctions _databaseFunctions;
        private readonly string _storage;

        public OrderFormPdfStore(ILoggerFunctions __loggerFunctions, IDatabaseFunctions __databaseFunctions, IConfiguration __configuration, IWebHostEnvironment __env)
        {
            _loggerFunctions = __loggerFunctions;
            _databaseFunctions = __databaseFunctions;
            string _path = __configuration["OrderFormPdf:StoragePath"] ?? "../../../storage/order-forms";
            _storage = Path.IsPathRooted(_path) ? _path : Path.GetFullPath(Path.Combine(__env.ContentRootPath, _path));
        }

        public async Task<(OrderFormPdfFile file, IFunctionReturn functionReturn)> GetAsync(Guid _saleId, CancellationToken _ct = default)
        {
            #region Local Variables
            string _methodName = "F:OrderFormPdf:Get";
            OrderFormPdfFile _returnFile = null;
            IFunctionReturn _functionReturn = new FunctionReturn();
            DataTable _dataTable = null;
            DataRow _row = null;
            string _number = null;
            string _file = null;
            #endregion

            try
            {
                (_functionReturn, _dataTable) = await _databaseFunctions.ExecuteSelectDataTableAsync(
                    " SELECT SaleNumber, CASE WHEN OrderWording IS NULL THEN 0 ELSE 1 END AS HasOrderForm FROM dbo.Sales WHERE PublicId = @id ",
                    new[] { P("@id", _saleId) }, _methodName, _ct);
                if (_functionReturn.Status == false)
                {
                    _returnFile = null;
                }
                else
                {
                    _row = _dataTable.FirstRow();
                    if (_row == null)
                    {
                        _returnFile = null;
                        _functionReturn = ApplicationCommonFunctions.NotFound("Sale not found", _methodName);
                    }
                    else if (_row.GetInt("HasOrderForm") == 0)
                    {
                        _returnFile = null;
                        _functionReturn = ApplicationCommonFunctions.NotFound("This sale was not saved with the order form, so it has no order form PDF.", _methodName);
                    }
                    else
                    {
                        _number = string.Concat(_row.GetText("SaleNumber").Split(Path.GetInvalidFileNameChars()));
                        _file = Path.Combine(_storage, _number, _number + ".pdf");
                        if (!File.Exists(_file))
                        {
                            _returnFile = null;
                            _functionReturn = ApplicationCommonFunctions.NotFound("The order form PDF is not saved yet. Open the order once in the User Panel to make it.", _methodName);
                        }
                        else
                        {
                            _returnFile = new OrderFormPdfFile { Content = await File.ReadAllBytesAsync(_file, _ct), FileName = _number + ".pdf" };
                            _functionReturn = new FunctionReturn { MethodName = _methodName };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                _returnFile = null;
                _functionReturn = ApplicationCommonFunctions.SystemError(_methodName);
            }

            return (_returnFile, _functionReturn);
        }
    }
}
