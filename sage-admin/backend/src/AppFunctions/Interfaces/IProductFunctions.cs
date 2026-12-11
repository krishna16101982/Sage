using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface IProductFunctions
    {
        /// <summary>Categories -> products -> plans. includeInactive=false returns only what can be sold.</summary>
        Task<(List<ProductCategoryDto> catalog, IFunctionReturn functionReturn)> GetCatalogAsync(bool _includeInactive, CancellationToken _ct = default);
        /// <summary>The product form's drop-downs: solution areas and distributors (inactive ones too, marked).</summary>
        Task<(ProductOptions options, IFunctionReturn functionReturn)> GetProductOptionsAsync(CancellationToken _ct = default);
        Task<(ProductCategoryDto category, IFunctionReturn functionReturn)> CreateCategoryAsync(HttpProductCategoryPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(ProductCategoryDto category, IFunctionReturn functionReturn)> UpdateCategoryAsync(long _id, HttpProductCategoryPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(ProductDto product, IFunctionReturn functionReturn)> CreateProductAsync(HttpProductPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(ProductDto product, IFunctionReturn functionReturn)> UpdateProductAsync(long _id, HttpProductPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(ProductPlanDto plan, IFunctionReturn functionReturn)> CreatePlanAsync(long _productId, HttpProductPlanPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(ProductPlanDto plan, IFunctionReturn functionReturn)> UpdatePlanAsync(long _id, HttpProductPlanPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        /// <summary>A plan's seat prices, newest financial year first.</summary>
        Task<(List<PlanSeatPriceYear> years, IFunctionReturn functionReturn)> GetSeatPricesAsync(long _planId, CancellationToken _ct = default);
        /// <summary>Replaces all seat ranges of one plan for one financial year (empty list = remove that year).</summary>
        Task<(PlanSeatPriceYear year, IFunctionReturn functionReturn)> SaveSeatPricesAsync(long _planId, int _fiscalYear, HttpPlanSeatPricesPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
