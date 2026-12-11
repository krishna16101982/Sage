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
        public Task<IActionResult> GetCatalog([FromQuery] bool includeInactive, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.View
            //*************************************************************
            return RunAsync<List<ProductCategoryDto>>("C:Products:GetCatalog", () => _productFunctions.GetCatalogAsync(includeInactive, _ct));
        }

        /// <summary>The product form's drop-downs: solution areas and distributors.</summary>
        [HttpGet]
        [Route("options")]
        [RequirePermission(PermissionConstants.ProductView)]
        public Task<IActionResult> GetProductOptions(CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.View
            //*************************************************************
            return RunAsync<ProductOptions>("C:Products:GetOptions", () => _productFunctions.GetProductOptionsAsync(_ct));
        }

        /// <summary>Create a category.</summary>
        [HttpPost]
        [Route("categories")]
        [RequirePermission(PermissionConstants.ProductAdd)]
        public Task<IActionResult> CreateCategory([FromBody] HttpProductCategoryPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Add
            //*************************************************************
            return RunAsync<ProductCategoryDto>("C:Products:CreateCategory", async () => await _productFunctions.CreateCategoryAsync(_params, await ActorIdAsync(_ct), ClientIp, _ct));
        }

        /// <summary>Edit a category (name, description, order, active). The code never changes.</summary>
        [HttpPut]
        [Route("categories/{id:long}")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> UpdateCategory(long id, [FromBody] HttpProductCategoryPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            return RunAsync<ProductCategoryDto>("C:Products:UpdateCategory", async () => await _productFunctions.UpdateCategoryAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct));
        }

        /// <summary>Create a product in an active category.</summary>
        [HttpPost]
        [RequirePermission(PermissionConstants.ProductAdd)]
        public Task<IActionResult> CreateProduct([FromBody] HttpProductPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Add
            //*************************************************************
            return RunAsync<ProductDto>("C:Products:CreateProduct", async () => await _productFunctions.CreateProductAsync(_params, await ActorIdAsync(_ct), ClientIp, _ct));
        }

        /// <summary>Edit a product (category, name, description, order, active). The code never changes.</summary>
        [HttpPut]
        [Route("{id:long}")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> UpdateProduct(long id, [FromBody] HttpProductPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            return RunAsync<ProductDto>("C:Products:UpdateProduct", async () => await _productFunctions.UpdateProductAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct));
        }

        /// <summary>Add a plan (price-list entry) to an active product.</summary>
        [HttpPost]
        [Route("{productId:long}/plans")]
        [RequirePermission(PermissionConstants.ProductAdd)]
        public Task<IActionResult> CreatePlan(long productId, [FromBody] HttpProductPlanPostParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Add
            //*************************************************************
            return RunAsync<ProductPlanDto>("C:Products:CreatePlan", async () => await _productFunctions.CreatePlanAsync(productId, _params, await ActorIdAsync(_ct), ClientIp, _ct));
        }

        /// <summary>Edit a plan, including its price and cost (affects future sales only).</summary>
        [HttpPut]
        [Route("plans/{id:long}")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> UpdatePlan(long id, [FromBody] HttpProductPlanPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            return RunAsync<ProductPlanDto>("C:Products:UpdatePlan", async () => await _productFunctions.UpdatePlanAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct));
        }

        /// <summary>A plan's seat prices by financial year (2027 = FY27, Apr 2026 to Mar 2027), newest first.</summary>
        [HttpGet]
        [Route("plans/{id:long}/seat-prices")]
        [RequirePermission(PermissionConstants.ProductView)]
        public Task<IActionResult> GetSeatPrices(long id, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.View
            //*************************************************************
            return RunAsync<List<PlanSeatPriceYear>>("C:Products:GetSeatPrices", () => _productFunctions.GetSeatPricesAsync(id, _ct));
        }

        /// <summary>Replace all seat ranges of a plan for one financial year (an empty list removes that year).</summary>
        [HttpPut]
        [Route("plans/{id:long}/seat-prices/{fiscalYear:int}")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> SaveSeatPrices(long id, int fiscalYear, [FromBody] HttpPlanSeatPricesPutParams _params, CancellationToken _ct)
        {
            //*************************************************************
            // Required Permission: Product.Edit
            //*************************************************************
            return RunAsync<PlanSeatPriceYear>("C:Products:SaveSeatPrices", async () => await _productFunctions.SaveSeatPricesAsync(id, fiscalYear, _params, await ActorIdAsync(_ct), ClientIp, _ct));
        }
    
        // ---------------- Module / Solutions and logos (DDL 037) ----------------

        /// <summary>Add a Module / Solution to a product (only chosen and shown on orders; plans stay the product's).</summary>
        [HttpPost]
        [Route("{productId:long}/modules")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> CreateModule(long productId, [FromBody] HttpProductModuleParams _params, CancellationToken _ct)
            => RunAsync<ProductModuleDto>("C:Products:CreateModule", async () => await _productModuleFunctions.SaveModuleAsync(productId, null, _params, await ActorIdAsync(_ct), ClientIp, _ct));

        /// <summary>Rename, reorder or turn off a module.</summary>
        [HttpPut]
        [Route("{productId:long}/modules/{id:long}")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> UpdateModule(long productId, long id, [FromBody] HttpProductModuleParams _params, CancellationToken _ct)
            => RunAsync<ProductModuleDto>("C:Products:UpdateModule", async () => await _productModuleFunctions.SaveModuleAsync(productId, id, _params, await ActorIdAsync(_ct), ClientIp, _ct));

        /// <summary>The product's logo (PNG as base64).</summary>
        [HttpGet]
        [Route("{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductView)]
        public Task<IActionResult> GetProductLogo(long id, CancellationToken _ct)
            => RunAsync<ProductLogoDto>("C:Products:GetLogo", () => _productModuleFunctions.GetLogoAsync(false, id, _ct));

        /// <summary>Upload the product's logo: { data: PNG as base64 }, at most 1 MB.</summary>
        [HttpPut]
        [Route("{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> SetProductLogo(long id, [FromBody] HttpLogoPutParams _params, CancellationToken _ct)
            => RunAsync<ProductLogoDto>("C:Products:SetLogo", async () => await _productModuleFunctions.SetLogoAsync(false, id, _params?.Data ?? string.Empty, await ActorIdAsync(_ct), ClientIp, _ct));

        [HttpDelete]
        [Route("{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> RemoveProductLogo(long id, CancellationToken _ct)
            => RunAsync<ProductLogoDto>("C:Products:RemoveLogo", async () => await _productModuleFunctions.SetLogoAsync(false, id, null, await ActorIdAsync(_ct), ClientIp, _ct));

        [HttpGet]
        [Route("modules/{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductView)]
        public Task<IActionResult> GetModuleLogo(long id, CancellationToken _ct)
            => RunAsync<ProductLogoDto>("C:Products:GetModuleLogo", () => _productModuleFunctions.GetLogoAsync(true, id, _ct));

        /// <summary>A module's own logo (printed instead of the product's).</summary>
        [HttpPut]
        [Route("modules/{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> SetModuleLogo(long id, [FromBody] HttpLogoPutParams _params, CancellationToken _ct)
            => RunAsync<ProductLogoDto>("C:Products:SetModuleLogo", async () => await _productModuleFunctions.SetLogoAsync(true, id, _params?.Data ?? string.Empty, await ActorIdAsync(_ct), ClientIp, _ct));

        [HttpDelete]
        [Route("modules/{id:long}/logo")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> RemoveModuleLogo(long id, CancellationToken _ct)
            => RunAsync<ProductLogoDto>("C:Products:RemoveModuleLogo", async () => await _productModuleFunctions.SetLogoAsync(true, id, null, await ActorIdAsync(_ct), ClientIp, _ct));
    
        /// <summary>The product's own order form wording (sections left empty use the general text of Settings).</summary>
        [HttpGet]
        [Route("{id:long}/wording")]
        [RequirePermission(PermissionConstants.ProductView)]
        public Task<IActionResult> GetWording(long id, CancellationToken _ct)
            => RunAsync<List<ProductWordingSection>>("C:Products:GetWording", () => _productModuleFunctions.GetWordingAsync(id, _ct));

        [HttpPut]
        [Route("{id:long}/wording")]
        [RequirePermission(PermissionConstants.ProductEdit)]
        public Task<IActionResult> SaveWording(long id, [FromBody] HttpProductWordingParams _params, CancellationToken _ct)
            => RunAsync<List<ProductWordingSection>>("C:Products:SaveWording", async () => await _productModuleFunctions.SaveWordingAsync(id, _params, await ActorIdAsync(_ct), ClientIp, _ct));
    }
}
