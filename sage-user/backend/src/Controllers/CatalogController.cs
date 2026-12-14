using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;
using SageUserApi.AppFunctions.Interfaces;
using SageUserApi.Globals;
using System;
using SageUserApi.AppValidations;
using SageUserApi.Models;

namespace SageUserApi.Controllers
{
    /// <summary>What can be sold: active categories > products > plans with price and cost.</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/catalog")]
    [ApiController]
    public class CatalogController : SalesControllerBase
    {
        private readonly ICatalogFunctions _catalogFunctions;

        public CatalogController(ILoggerFunctions __loggerFunctions, IApiResponse __apiResponse, ISalesUserContextFunctions __userContext, ICatalogFunctions __catalogFunctions)
            : base(__loggerFunctions, __apiResponse, __userContext)
        {
            _catalogFunctions = __catalogFunctions;
        }

        /// <summary>Company rules for the sale page: maximum discount %, backdating limit, sale number prefix.</summary>
        [HttpGet("rules")]
        public async Task<IActionResult> GetRules(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Catalog:GetRules";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                SageUserApi.Models.SalesRules _rules = await _catalogFunctions.GetSalesRulesAsync(_ct);
                if (new SageCommonLib.Models.FunctionReturn { MethodName = "C:Catalog:GetRules" }.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, new SageCommonLib.Models.FunctionReturn { MethodName = "C:Catalog:GetRules" });
                }
                else
                {
                    //good return
                    return SuccessResult(_rules, new SageCommonLib.Models.FunctionReturn { MethodName = "C:Catalog:GetRules" });
                }
            }
            catch (Exception ex)
            {
                _loggerFunctions.Error(_methodName, ex.Message, ex);
                return ApplicationCommonFunctions.SystemErrorResult(_apiResponse);
            }
        }

        /// <summary>
        /// What can be sold. fiscalYear (e.g. 2027 = FY27): seat prices of that year instead of this one (the Edit order page).
        /// orderForm=true (the New order form): also active products with no active plan yet (shown greyed out) and
        /// open-price plans (price 0, entered on the order form); without it both are left out (the simple sale page).
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetCatalog([FromQuery] int? fiscalYear, [FromQuery] bool orderForm, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: signed-in sales user
            //*************************************************************
            string _methodName = "C:Catalog:GetCatalog";
            try
            {
                (SalesUserContext _user, IActionResult _denied) = await CurrentUserAsync(_methodName, _ct);
                if (_denied != null)
                {
                    return _denied;
                }
                var (_catalog, _functionReturn) = await _catalogFunctions.GetCatalogAsync(fiscalYear is >= 2000 and <= 2100 ? fiscalYear : null, _ct, orderForm);
                if (_functionReturn.Status == false)
                {
                    return ApplicationCommonFunctions.ErrorResult(_apiResponse, _functionReturn);
                }
                else
                {
                    //good return
                    return SuccessResult(_catalog, _functionReturn);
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
