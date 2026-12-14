using System;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.AppFunctions;
using SageCommonLib.Models.Interfaces;
using SageAdminApi.Models;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface IOrderFormPdfStore
    {
        /// <summary>The order form PDF the User Panel saved for this sale ({StoragePath}/{SaleNumber}/{SaleNumber}.pdf).</summary>
        Task<(OrderFormPdfFile file, IFunctionReturn functionReturn)> GetAsync(Guid _saleId, CancellationToken _ct = default);
    }
}
