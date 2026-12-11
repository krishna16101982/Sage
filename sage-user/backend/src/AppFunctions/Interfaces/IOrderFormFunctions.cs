using System;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.Models.Interfaces;
using SageUserApi.Models;
using SageUserApi.Models.HttpPost;

namespace SageUserApi.AppFunctions.Interfaces
{
    public interface IOrderFormFunctions
    {
        Task<(OrderFormOptions options, IFunctionReturn functionReturn)> GetOptionsAsync(CancellationToken _ct = default);
        Task<(SaleDto sale, IFunctionReturn functionReturn)> CreateOrderAsync(HttpOrderFormPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        /// <summary>Edits an active order-form order (the seller or their manager); same checks and price rules as saving it.</summary>
        /// <summary>Order forms list: Draft / Sent to DocuSign / Signed, or Cancelled (cancels the sale, or asks the manager to).</summary>
        Task<(SaleDto sale, IFunctionReturn functionReturn)> SetTrackingAsync(Guid _saleId, HttpOrderTrackingParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        Task<(SaleDto sale, IFunctionReturn functionReturn)> UpdateOrderAsync(Guid _saleId, HttpOrderFormPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        Task<(OrderDetailsDto details, IFunctionReturn functionReturn)> GetOrderDetailsAsync(Guid _saleId, SalesUserContext _user, CancellationToken _ct = default);
    }
}
