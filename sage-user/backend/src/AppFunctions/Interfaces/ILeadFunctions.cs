using System;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SageUserApi.Models;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;

namespace SageUserApi.AppFunctions.Interfaces
{
    /// <summary>Lead Records: everyone sees every lead; the creator and their manager change it; managers delete it.</summary>
    public interface ILeadFunctions
    {
        /// <summary>One page of leads (dbo.usp_Lead_GetPaged), each with what _user may do with it.</summary>
        Task<(PagedResult<LeadDto> result, IFunctionReturn functionReturn)> GetLeadsAsync(LeadFilter _filter, SalesUserContext _user, CancellationToken _ct = default);
        Task<(LeadDto lead, IFunctionReturn functionReturn)> GetLeadAsync(Guid _id, SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>The Home dashboard figures (dbo.usp_Lead_Summary): every lead, or only _user's (_mine).</summary>
        Task<(LeadSummary summary, IFunctionReturn functionReturn)> GetSummaryAsync(bool _mine, SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>Product, source and billing-cycle lists (active values), statuses, lead types and sales users.</summary>
        Task<(LeadOptions options, IFunctionReturn functionReturn)> GetOptionsAsync(CancellationToken _ct = default);
        /// <summary>Adds (_id null) or changes a lead; the company cannot change.</summary>
        Task<(LeadDto lead, IFunctionReturn functionReturn)> SaveLeadAsync(Guid? _id, HttpLeadPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        Task<IFunctionReturn> DeleteLeadAsync(Guid _id, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        /// <summary>A lead's comments, newest first (paged in dbo.usp_LeadComment_GetPaged).</summary>
        Task<(PagedResult<LeadCommentDto> result, IFunctionReturn functionReturn)> GetCommentsAsync(Guid _id, HttpPaging _paging, SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>Any active sales user comments on any lead; the comment also goes to the lead's updates.</summary>
        Task<(LeadCommentDto comment, IFunctionReturn functionReturn)> AddCommentAsync(Guid _id, HttpLeadCommentPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        /// <summary>"View All Updates": a lead's history, newest first (paged in dbo.usp_LeadUpdate_GetPaged).</summary>
        Task<(PagedResult<LeadUpdateDto> result, IFunctionReturn functionReturn)> GetUpdatesAsync(Guid _id, HttpPaging _paging, SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>A quotation saved with "No lead": creates a Proposal lead for its company and primary contact and makes it
        /// the quotation's lead (Won when the quotation is approved). Returns the lead, or null (failures are logged; the
        /// quotation stays saved).</summary>
        Task<LeadDto> CreateForQuoteAsync(Guid _saleId, Guid _companyId, OrderContactParams _contact, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
    }
}
