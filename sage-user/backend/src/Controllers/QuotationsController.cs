using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.Globals;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models.Filter;
using SageUserApi.AppValidations;
using SageUserApi.Models;

namespace SageUserApi.Controllers
{
    /// <summary>
    /// Quotations (DDL 056): the Quotation Status (Approved / Rejected), the log and the comments of a quotation, for its
    /// seller or their manager. Quotations are listed with GET api/user/sales?quotes=true and saved with the order form
    /// (POST api/user/order-form with asQuotation and the lead).
    /// </summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/quotations")]
    [ApiController]
    [Authorize]
    public class QuotationsController : SalesControllerBase
    {
        private readonly IQuotationFunctions _quotationFunctions;
        private readonly IOrderFormPdfFunctions _orderFormPdfFunctions;

        public QuotationsController(ILoggerFunctions __loggerFunctions, IApiResponse __apiResponse, ISalesUserContextFunctions __userContext,
                                    IQuotationFunctions __quotationFunctions, IOrderFormPdfFunctions __orderFormPdfFunctions)
            : base(__loggerFunctions, __apiResponse, __userContext)
        {
            _quotationFunctions = __quotationFunctions;
            _orderFormPdfFunctions = __orderFormPdfFunctions;
        }

        /// <summary>Approved (an order from now on, with an order number; its lead becomes Won) or Rejected, with an optional comment.</summary>
        [HttpPut("{saleId:guid}/status")]
        public async Task<IActionResult> SetStatus(Guid saleId, [FromBody] HttpQuotationStatusParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Quotations:SetStatus";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_sale, _functionReturn) = await _quotationFunctions.SetStatusAsync(saleId, _params, _user, ClientIp, _ct);
                // Approved: the PDF is made again under the order number.
                if (_functionReturn.Status && _sale != null && _sale.QuoteStatus == "Approved") await _orderFormPdfFunctions.CreateAsync(_sale.Id, _user, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_sale, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The quotation's log (generated, approved / rejected: who and when) and comments, newest first. kind=Comment: comments only.</summary>
        [HttpGet("{saleId:guid}/updates")]
        public async Task<IActionResult> GetUpdates(Guid saleId, [FromQuery] string kind, [FromQuery] HttpPaging _paging, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Quotations:GetUpdates";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_result, _functionReturn) = await _quotationFunctions.GetUpdatesAsync(saleId, kind, _paging, _user, _ct);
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

        [HttpPost("{saleId:guid}/comments")]
        public async Task<IActionResult> AddComment(Guid saleId, [FromBody] HttpQuotationCommentParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Quotations:AddComment";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_comment, _functionReturn) = await _quotationFunctions.AddCommentAsync(saleId, _params, _user, ClientIp, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_comment, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }
    }
}
