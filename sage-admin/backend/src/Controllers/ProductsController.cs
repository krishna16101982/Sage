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
using SageAdminApi.Models.HttpPost;
using SageCommonLib.AppFunctions.Interfaces;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.Controllers
{
    /// <summary>Product catalog: categories, products and plans (price list).</summary>
    [Route(ApplicationConstants.Api.RoutePrefix + "/products")]
    [ApiController]
    public class ProductsController : AdminControllerBase
    {
        private readonly IProductFunctions _productFunctions;
        private readonly IProductModuleFunctions _productModuleFunctions;

        public ProductsController(ILoggerFunctions __loggerFunctions, IProductFunctions __productFunctions, IProductModuleFunctions __productModuleFunctions, IAuthorizationFunctions __authorizationFunctions, IApiResponse __apiResponse)
            : base(__loggerFunctions, __apiResponse, __authorizationFunctions)
        {
            _productFunctions = __productFunctions;
            _productModuleFunctions = __productModuleFunctions;
        }

        /// <summary>Categories with their products and plans. includeInactive=true for management screens.</summary>
        [HttpGet]
        [Route("catalog")]
        [RequirePermission(PermissionConstants.ProductView)]
        public async Task<IActionResult> GetCatalog([FromQuery] bool includeInactive, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.View
            //*************************************************************
            string _methodName = "C:Products:GetCatalog";
            try
            {
                (List<ProductCategoryDto> _result, IFunctionReturn _functionReturn) = await _productFunctions.GetCatalogAsync(includeInactive, _ct);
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

        /// <summary>The product form's drop-downs: solution areas and distributors.</summary>
        [HttpGet]
        [Route("options")]
        [RequirePermission(PermissionConstants.ProductView)]
        public async Task<IActionResult> GetProductOptions(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.View
            //*************************************************************
            string _methodName = "C:Products:GetOptions";
            try
            {
                (ProductOptions _result, IFunctionReturn _functionReturn) = await _productFunctions.GetProductOptionsAsync(_ct);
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

        /// <summary>Create a category.</summary>
        [HttpPost]
        [Route("categories")]
        [RequirePermission(PermissionConstants.ProductAdd)]
        public async Task<IActionResult> CreateCategory([FromBody] HttpProductCategoryPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Add
            //*************************************************************
            string _methodName = "C:Products:CreateCategory";
            try
            {
                (ProductCategoryDto _result, IFunctionReturn _functionReturn) = await _productFunctions.CreateCategoryAsync(_params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Edit a category (name, description, order, active). The code never changes.</summary>
        [HttpPut]
        [Route("categories/{id:long}")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> UpdateCategory(long id, [FromBody] HttpProductCategoryPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:UpdateCategory";
            try
            {
                (ProductCategoryDto _result, IFunctionReturn _functionReturn) = await _productFunctions.UpdateCategoryAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Create a product in an active category.</summary>
        [HttpPost]
        [RequirePermission(PermissionConstants.ProductAdd)]
        public async Task<IActionResult> CreateProduct([FromBody] HttpProductPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Add
            //*************************************************************
            string _methodName = "C:Products:CreateProduct";
            try
            {
                (ProductDto _result, IFunctionReturn _functionReturn) = await _productFunctions.CreateProductAsync(_params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Edit a product (category, name, description, order, active). The code never changes.</summary>
        [HttpPut]
        [Route("{id:long}")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> UpdateProduct(long id, [FromBody] HttpProductPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:UpdateProduct";
            try
            {
                (ProductDto _result, IFunctionReturn _functionReturn) = await _productFunctions.UpdateProductAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Add a plan (price-list entry) to an active product.</summary>
        [HttpPost]
        [Route("{productId:long}/plans")]
        [RequirePermission(PermissionConstants.ProductAdd)]
        public async Task<IActionResult> CreatePlan(long productId, [FromBody] HttpProductPlanPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Add
            //*************************************************************
            string _methodName = "C:Products:CreatePlan";
            try
            {
                (ProductPlanDto _result, IFunctionReturn _functionReturn) = await _productFunctions.CreatePlanAsync(productId, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Edit a plan, including its price and cost (affects future sales only).</summary>
        [HttpPut]
        [Route("plans/{id:long}")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> UpdatePlan(long id, [FromBody] HttpProductPlanPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:UpdatePlan";
            try
            {
                (ProductPlanDto _result, IFunctionReturn _functionReturn) = await _productFunctions.UpdatePlanAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>A plan's seat prices by financial year (2027 = FY27, Apr 2026 to Mar 2027), newest first.</summary>
        [HttpGet]
        [Route("plans/{id:long}/seat-prices")]
        [RequirePermission(PermissionConstants.ProductView)]
        public async Task<IActionResult> GetSeatPrices(long id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.View
            //*************************************************************
            string _methodName = "C:Products:GetSeatPrices";
            try
            {
                (List<PlanSeatPriceYear> _result, IFunctionReturn _functionReturn) = await _productFunctions.GetSeatPricesAsync(id, _ct);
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

        /// <summary>Replace all seat ranges of a plan for one financial year (an empty list removes that year).</summary>
        [HttpPut]
        [Route("plans/{id:long}/seat-prices/{fiscalYear:int}")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> SaveSeatPrices(long id, int fiscalYear, [FromBody] HttpPlanSeatPricesPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:SaveSeatPrices";
            try
            {
                (PlanSeatPriceYear _result, IFunctionReturn _functionReturn) = await _productFunctions.SaveSeatPricesAsync(id, fiscalYear, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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
    
        // ---------------- Module / Solutions and logos (DDL 037) ----------------

        /// <summary>Add a Module / Solution to a product (only chosen and shown on orders; plans stay the product's).</summary>
        [HttpPost]
        [Route("{productId:long}/modules")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> CreateModule(long productId, [FromBody] HttpProductModuleParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:CreateModule";
            try
            {
                (ProductModuleDto _result, IFunctionReturn _functionReturn) = await _productModuleFunctions.SaveModuleAsync(productId, null, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>Rename, reorder or turn off a module.</summary>
        [HttpPut]
        [Route("{productId:long}/modules/{id:long}")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> UpdateModule(long productId, long id, [FromBody] HttpProductModuleParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:UpdateModule";
            try
            {
                (ProductModuleDto _result, IFunctionReturn _functionReturn) = await _productModuleFunctions.SaveModuleAsync(productId, id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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

        /// <summary>The product's logo (PNG as base64).</summary>
        [HttpGet]
        [Route("{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductView)]
        public async Task<IActionResult> GetProductLogo(long id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.View
            //*************************************************************
            string _methodName = "C:Products:GetLogo";
            try
            {
                (ProductLogoDto _result, IFunctionReturn _functionReturn) = await _productModuleFunctions.GetLogoAsync(false, id, _ct);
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

        /// <summary>Upload the product's logo: { data: PNG as base64 }, at most 1 MB.</summary>
        [HttpPut]
        [Route("{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> SetProductLogo(long id, [FromBody] HttpLogoPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:SetLogo";
            try
            {
                (ProductLogoDto _result, IFunctionReturn _functionReturn) = await _productModuleFunctions.SetLogoAsync(false, id, _params?.Data ?? string.Empty, await ActorIdAsync(_ct), ClientIp, _ct);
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

        [HttpDelete]
        [Route("{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> RemoveProductLogo(long id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:RemoveLogo";
            try
            {
                (ProductLogoDto _result, IFunctionReturn _functionReturn) = await _productModuleFunctions.SetLogoAsync(false, id, null, await ActorIdAsync(_ct), ClientIp, _ct);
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

        [HttpGet]
        [Route("modules/{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductView)]
        public async Task<IActionResult> GetModuleLogo(long id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.View
            //*************************************************************
            string _methodName = "C:Products:GetModuleLogo";
            try
            {
                (ProductLogoDto _result, IFunctionReturn _functionReturn) = await _productModuleFunctions.GetLogoAsync(true, id, _ct);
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

        /// <summary>A module's own logo (printed instead of the product's).</summary>
        [HttpPut]
        [Route("modules/{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> SetModuleLogo(long id, [FromBody] HttpLogoPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:SetModuleLogo";
            try
            {
                (ProductLogoDto _result, IFunctionReturn _functionReturn) = await _productModuleFunctions.SetLogoAsync(true, id, _params?.Data ?? string.Empty, await ActorIdAsync(_ct), ClientIp, _ct);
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

        [HttpDelete]
        [Route("modules/{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> RemoveModuleLogo(long id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:RemoveModuleLogo";
            try
            {
                (ProductLogoDto _result, IFunctionReturn _functionReturn) = await _productModuleFunctions.SetLogoAsync(true, id, null, await ActorIdAsync(_ct), ClientIp, _ct);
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
    
        /// <summary>The product's own order form wording (sections left empty use the general text of Settings).</summary>
        [HttpGet]
        [Route("{id:long}/wording")]
        [RequirePermission(PermissionConstants.ProductView)]
        public async Task<IActionResult> GetWording(long id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.View
            //*************************************************************
            string _methodName = "C:Products:GetWording";
            try
            {
                (List<ProductWordingSection> _result, IFunctionReturn _functionReturn) = await _productModuleFunctions.GetWordingAsync(id, _ct);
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

        [HttpPut]
        [Route("{id:long}/wording")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public async Task<IActionResult> SaveWording(long id, [FromBody] HttpProductWordingParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            string _methodName = "C:Products:SaveWording";
            try
            {
                (List<ProductWordingSection> _result, IFunctionReturn _functionReturn) = await _productModuleFunctions.SaveWordingAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct);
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
    }
}
