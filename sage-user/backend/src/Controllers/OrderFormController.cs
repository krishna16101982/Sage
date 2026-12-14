using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.Globals;
using SageUserApi.Models;
using SageUserApi.Models.HttpPost;
using SageUserApi.AppValidations;

namespace SageUserApi.Controllers
{
    /// <summary>
    /// The "New order form": its lists and defaults, saving an order (a sale with GST, free months, billing and payment
    /// terms, contacts and bill-to address) and reading those details for a sale. POST api/user/sales is unchanged.
    /// </summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/order-form")]
    [ApiController]
    [Authorize]
    public class OrderFormController : SalesControllerBase
    {
        private readonly IOrderFormFunctions _orderFormFunctions;
        private readonly IOrderFormPdfFunctions _orderFormPdfFunctions;
        private readonly ILeadFunctions _leadFunctions;

        public OrderFormController(ILoggerFunctions __loggerFunctions, IApiResponse __apiResponse, ISalesUserContextFunctions __userContext, IOrderFormFunctions __orderFormFunctions,
                                   IOrderFormPdfFunctions __orderFormPdfFunctions, ILeadFunctions __leadFunctions)
            : base(__loggerFunctions, __apiResponse, __userContext)
        {
            _orderFormFunctions = __orderFormFunctions;
            _orderFormPdfFunctions = __orderFormPdfFunctions;
            _leadFunctions = __leadFunctions;
        }

        /// <summary>Billing / payment lists (active values, defaults marked), default GST, most free months, discount and backdating limits.</summary>
        [HttpGet("options")]
        public async Task<IActionResult> GetOptions(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:OrderForm:GetOptions";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_options, _functionReturn) = await _orderFormFunctions.GetOptionsAsync(_ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_options, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>Saves an order: a sale (same price-list rules as POST api/user/sales) with its order-form details. 201 with the sale.</summary>
        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] HttpOrderFormPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:OrderForm:CreateOrder";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_sale, _functionReturn) = await _orderFormFunctions.CreateOrderAsync(_params, _user, ClientIp, _ct);
                // The order form PDF is made and saved by order number right away (a failure is logged; it is made again when opened).
                if (_functionReturn.Status && _sale != null) await _orderFormPdfFunctions.CreateAsync(_sale.Id, _user, _ct);
                // A lead given is linked by the procedure; the quotation becomes the lead's order when approved.
                if (_functionReturn.Status && _sale != null)
                {
                    if (_params?.LeadId == null)
                    {
                        // "No lead": a Proposal lead is created for the same company (its other fields are filled in later).
                        LeadDto _lead = await _leadFunctions.CreateForQuoteAsync(_sale.Id, _sale.CustomerId, _params?.PrimaryContact, _user, ClientIp, _ct);
                        if (_lead != null)
                        {
                            _sale.LeadId = _lead.Id;
                            _sale.LeadNumber = _lead.LeadNumber;
                        }
                    }
                }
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

        /// <summary>
        /// Edits an order saved with the order form: the seller or their manager, while it is active with no cancellation
        /// request waiting. Same body and checks as saving one; the sale number stays and the PDF is made again.
        /// </summary>
        [HttpPut("{saleId:guid}")]
        public async Task<IActionResult> UpdateOrder(Guid saleId, [FromBody] HttpOrderFormPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:OrderForm:UpdateOrder";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_sale, _functionReturn) = await _orderFormFunctions.UpdateOrderAsync(saleId, _params, _user, ClientIp, _ct);
                if (_functionReturn.Status && _sale != null) await _orderFormPdfFunctions.CreateAsync(_sale.Id, _user, _ct);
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

        /// <summary>
        /// Order forms list: changes the tracking status. Cancelled (with reason) cancels the sale for a manager, or sends a
        /// cancellation request for a sales person their manager allowed.
        /// </summary>
        [HttpPut("{saleId:guid}/tracking")]
        public async Task<IActionResult> SetTracking(Guid saleId, [FromBody] HttpOrderTrackingParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:OrderForm:SetTracking";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_sale, _functionReturn) = await _orderFormFunctions.SetTrackingAsync(saleId, _params, _user, ClientIp, _ct);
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

        /// <summary>The order-form details of a sale the user may see (hasOrderForm = false for a sale from the simple page).</summary>
        [HttpGet("{saleId:guid}")]
        public async Task<IActionResult> GetOrderDetails(Guid saleId, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:OrderForm:GetOrderDetails";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_details, _functionReturn) = await _orderFormFunctions.GetOrderDetailsAsync(saleId, _user, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_details, _functionReturn);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>The order form PDF ({SaleNumber}.pdf). download=true saves it; otherwise it opens in the browser (preview).</summary>
        [HttpGet("{saleId:guid}/pdf")]
        public async Task<IActionResult> GetPdf(Guid saleId, [FromQuery] bool download, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:OrderForm:GetPdf";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_file, _functionReturn) = await _orderFormPdfFunctions.GetAsync(saleId, _user, _ct);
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
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        private const string WordType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        /// <summary>The saved order as a Word file ({SaleNumber}.docx), to change in Word.</summary>
        [HttpGet("{saleId:guid}/word")]
        public async Task<IActionResult> GetWord(Guid saleId, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:OrderForm:GetWord";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_file, _functionReturn) = await _orderFormPdfFunctions.GetWordAsync(saleId, _user, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    Response.Headers.CacheControl = "no-store";
                    return File(_file.Content, WordType, _file.FileName);
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>
        /// Download PDF / Download Word / Preview PDF on the order form, before it is saved: the page's values as a file
        /// (?format=pdf|word). download=true saves it; a PDF without download opens in the browser. Nothing is saved.
        /// </summary>
        [HttpPost("preview")]
        public async Task<IActionResult> Preview([FromBody] HttpOrderFormPreviewParams _params, [FromQuery] string format, [FromQuery] bool download, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:OrderForm:Preview";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_file, _functionReturn) = await _orderFormPdfFunctions.PreviewAsync(_params, format, _user, _ct);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    Response.Headers.CacheControl = "no-store";
                    bool _word = _file.FileName.EndsWith(".docx", StringComparison.OrdinalIgnoreCase);
                    if (_word) return File(_file.Content, WordType, _file.FileName);
                    if (download) return File(_file.Content, "application/pdf", _file.FileName);
                    Response.Headers.ContentDisposition = $"inline; filename=\"{_file.FileName}\"";
                    return File(_file.Content, "application/pdf");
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
