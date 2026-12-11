using System;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SageUserApi.Models;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models.Filter;

namespace SageUserApi.AppFunctions.Interfaces
{
    /// <summary>Quotations (DDL 056): order forms made from a Proposal lead that wait for Approved / Rejected.</summary>
    public interface IQuotationFunctions
    {
        /// <summary>The seller or their manager approves (it becomes an order, the lead Won) or rejects a waiting quotation.</summary>
        Task<(SaleDto sale, IFunctionReturn functionReturn)> SetStatusAsync(Guid _saleId, HttpQuotationStatusParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        Task<(QuotationUpdateDto comment, IFunctionReturn functionReturn)> AddCommentAsync(Guid _saleId, HttpQuotationCommentParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        /// <summary>The quotation's log and comments, newest first; _kind "Comment" = comments only.</summary>
        Task<(PagedResult<QuotationUpdateDto> result, IFunctionReturn functionReturn)> GetUpdatesAsync(Guid _saleId, string _kind, HttpPaging _paging, SalesUserContext _user, CancellationToken _ct = default);
    }
}
