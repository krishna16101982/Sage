using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageAdminApi.AppFunctions;
using SageAdminApi.AppFunctions.Interfaces;
using SageAdminApi.AppValidations;
using SageAdminApi.Globals;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Filter;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.Controllers
{
    /// <summary>Sales recorded in the User Panel, read-only: by sales person, manager-wise, totals per person / manager, and CSV exports.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/sales")]
    [ApiController]
    public class SalesController : AdminControllerBase
    {
        private readonly ISalesReportFunctions _salesReportFunctions;

        public SalesController(ILoggerFunctions __loggerFunctions, ISalesReportFunctions __salesReportFunctions, IAuthorizationFunctions __authorizationFunctions, IApiResponse __apiResponse)
            : base(__loggerFunctions, __apiResponse, __authorizationFunctions)
        {
            _salesReportFunctions = __salesReportFunctions;
        }

        /// <summary>All sales. Filters: sellerId, managerId (the manager's own sales + their team's), customerId, search, status,
        /// soldFrom, soldTo. Sort: soldAt, saleNumber, customer, product, seller, saleAmount, renewalDate. Totals cover active sales.</summary>
        [HttpGet]
        [RequirePermission(PermissionConstants.SalesView)]
        public async Task<IActionResult> GetSales([FromQuery] AdminSaleFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Sales.View
            //*************************************************************
            string _methodName = "C:Sales:GetSales";
            try
            {
                (AdminSalesPage _result, IFunctionReturn _functionReturn) = await _salesReportFunctions.GetSalesAsync(_filter, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_result, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Totals per sales person (groupBy=seller) or per manager and team (groupBy=manager), for soldFrom..soldTo.</summary>
        [HttpGet("summary")]
        [RequirePermission(PermissionConstants.SalesView)]
        public async Task<IActionResult> GetSummary([FromQuery] SalesSummaryFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Sales.View
            //*************************************************************
            string _methodName = "C:Sales:GetSummary";
            try
            {
                (List<SalesSummaryRow> _result, IFunctionReturn _functionReturn) = await _salesReportFunctions.GetSummaryAsync(_filter, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_result, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The sales list as a CSV file: same filters and sort as GET (no paging), up to 50,000 sales. Each export is audited.</summary>
        [HttpGet("export")]
        [RequirePermission(PermissionConstants.SalesView)]
        public async Task<IActionResult> ExportSales([FromQuery] AdminSaleFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Sales.View
            //*************************************************************
            string _methodName = "C:Sales:ExportSales";
            try
            {
                long? _actorId = await ActorIdAsync(_ct);
                (ExportFile _file, IFunctionReturn _functionReturn) = await _salesReportFunctions.ExportSalesAsync(_filter, _actorId, ApplicationCommonFunctions.GetClientIp(HttpContext), _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    Response.Headers.CacheControl = "no-store";
                    Response.Headers["X-Row-Count"] = _file.RowCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    return File(_file.Content, "text/csv; charset=utf-8", _file.FileName);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The summary (groupBy=seller or manager, soldFrom..soldTo) as a CSV file with a total row. Each export is audited.</summary>
        [HttpGet("summary/export")]
        [RequirePermission(PermissionConstants.SalesView)]
        public async Task<IActionResult> ExportSummary([FromQuery] SalesSummaryFilter _filter, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Sales.View
            //*************************************************************
            string _methodName = "C:Sales:ExportSummary";
            try
            {
                long? _actorId = await ActorIdAsync(_ct);
                (ExportFile _file, IFunctionReturn _functionReturn) = await _salesReportFunctions.ExportSummaryAsync(_filter, _actorId, ApplicationCommonFunctions.GetClientIp(HttpContext), _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    Response.Headers.CacheControl = "no-store";
                    Response.Headers["X-Row-Count"] = _file.RowCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    return File(_file.Content, "text/csv; charset=utf-8", _file.FileName);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Sales persons and managers, for the filters.</summary>
        [HttpGet("sellers")]
        [RequirePermission(PermissionConstants.SalesView)]
        public async Task<IActionResult> GetSellers(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Sales.View
            //*************************************************************
            string _methodName = "C:Sales:GetSellers";
            try
            {
                (List<SellerOption> _result, IFunctionReturn _functionReturn) = await _salesReportFunctions.GetSellersAsync(_ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_result, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        [HttpGet("{id:guid}")]
        [RequirePermission(PermissionConstants.SalesView)]
        public async Task<IActionResult> GetSale(Guid id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Sales.View
            //*************************************************************
            string _methodName = "C:Sales:GetSale";
            try
            {
                (AdminSaleDto _result, IFunctionReturn _functionReturn) = await _salesReportFunctions.GetSaleAsync(id, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_result, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The sale's log (quotation generated, tracking status changes, approved / rejected, comments), newest first.</summary>
        [HttpGet("{id:guid}/updates")]
        [RequirePermission(PermissionConstants.SalesView)]
        public async Task<IActionResult> GetSaleUpdates(Guid id, [FromQuery] HttpPaging _paging, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Sales.View
            //*************************************************************
            string _methodName = "C:Sales:GetSaleUpdates";
            try
            {
                (PagedResult<AdminSaleUpdateDto> _result, IFunctionReturn _functionReturn) = await _salesReportFunctions.GetSaleUpdatesAsync(id, _paging, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_result, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The order form PDF saved by the User Panel ({SaleNumber}.pdf). download=true saves it; otherwise it opens (preview).</summary>
        [HttpGet("{id:guid}/order-form-pdf")]
        [RequirePermission(PermissionConstants.SalesView)]
        public async Task<IActionResult> GetOrderFormPdf(Guid id, [FromQuery] bool download, [FromServices] IOrderFormPdfStore _store, CancellationToken _ct)
        {
            try
            {
                (OrderFormPdfFile _file, IFunctionReturn _functionReturn) = await _store.GetAsync(id, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    Response.Headers.CacheControl = "no-store";
                    if (download) return File(_file.Content, "application/pdf", _file.FileName);
                    Response.Headers.ContentDisposition = $"inline; filename=\"{_file.FileName}\"";
                    return File(_file.Content, "application/pdf");
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error("C:Sales:GetOrderFormPdf", ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }
    }
}
