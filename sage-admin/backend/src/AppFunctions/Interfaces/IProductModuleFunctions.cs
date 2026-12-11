using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.AppFunctions.Interfaces
{
    /// <summary>Product Catalog: Module / Solutions of a product, and product / module logos for the order form.</summary>
    public interface IProductModuleFunctions
    {
        Task<(ProductModuleDto module, IFunctionReturn functionReturn)> SaveModuleAsync(long _productId, long? _id, HttpProductModuleParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        /// <summary>_module: a module's logo (else the product's).</summary>
        Task<(ProductLogoDto logo, IFunctionReturn functionReturn)> GetLogoAsync(bool _module, long _id, CancellationToken _ct = default);
        /// <summary>Sets (PNG as base64) or removes (_data null) a logo.</summary>
        Task<(ProductLogoDto logo, IFunctionReturn functionReturn)> SetLogoAsync(bool _module, long _id, string _data, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        /// <summary>The product's own order form wording, section by section, with the general text (DDL 041).</summary>
        Task<(List<ProductWordingSection> sections, IFunctionReturn functionReturn)> GetWordingAsync(long _productId, CancellationToken _ct = default);
        Task<(List<ProductWordingSection> sections, IFunctionReturn functionReturn)> SaveWordingAsync(long _productId, HttpProductWordingParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
