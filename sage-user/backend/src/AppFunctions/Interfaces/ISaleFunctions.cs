using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;
using SageUserApi.Models;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;

namespace SageUserApi.AppFunctions.Interfaces
{
    public interface ISaleFunctions
    {
        Task<(SalesPage result, IFunctionReturn functionReturn)> GetSalesAsync(SaleFilter _filter, SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>A sale the user made, or one made by a member of their team.</summary>
        Task<(SaleDto sale, IFunctionReturn functionReturn)> GetSaleAsync(Guid _id, SalesUserContext _user, CancellationToken _ct = default);
        Task<(SaleDto sale, IFunctionReturn functionReturn)> CreateSaleAsync(HttpSalePostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        Task<(SaleDto sale, IFunctionReturn functionReturn)> CancelSaleAsync(Guid _id, HttpSaleCancelParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        Task<(List<TeamMember> members, IFunctionReturn functionReturn)> GetTeamMembersAsync(SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>A sales manager adds a sales person to their own team (temporary password, changed at first sign-in).</summary>
        /// <summary>A sales manager activates or deactivates a member of their own team (deactivating signs them out).</summary>
        Task<(TeamMember member, IFunctionReturn functionReturn)> SetTeamMemberStatusAsync(Guid _memberId, HttpTeamMemberStatusParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        Task<(TeamMember member, IFunctionReturn functionReturn)> CreateTeamMemberAsync(HttpTeamMemberPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        /// <summary>A sales person (allowed by their manager) asks to cancel one of their own sales.</summary>
        Task<(CancelRequestDto request, IFunctionReturn functionReturn)> CreateCancelRequestAsync(Guid _saleId, HttpSaleCancelParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        /// <summary>Managers: requests on their team's sales. Sales persons: their own requests.</summary>
        /// <summary>One page of cancellation requests (dbo.usp_SaleCancelRequest_GetPaged): a manager's team's, or a sales person's own.</summary>
        Task<(PagedResult<CancelRequestDto> result, IFunctionReturn functionReturn)> GetCancelRequestsAsync(string _status, HttpPaging _paging, SalesUserContext _user, CancellationToken _ct = default);
        Task<(CancelRequestDto request, IFunctionReturn functionReturn)> DecideCancelRequestAsync(Guid _requestId, bool _approve, HttpCancelDecisionParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        Task<(TeamMember member, IFunctionReturn functionReturn)> SetCancelPermissionAsync(Guid _memberId, HttpCancelPermissionParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
    }
}
