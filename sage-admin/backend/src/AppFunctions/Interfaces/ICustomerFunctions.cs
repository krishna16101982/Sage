using System;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface ICustomerFunctions
    {
        Task<(PagedResult<CustomerDto> result, IFunctionReturn functionReturn)> GetCustomersAsync(CustomerFilter _filter, CancellationToken _ct = default);
        /// <summary>The company page's drop-downs (lists and sales users).</summary>
        Task<(SageCommonLib.Models.CompanyOptions options, IFunctionReturn functionReturn)> GetOptionsAsync(CancellationToken _ct = default);
        Task<(CustomerDto customer, IFunctionReturn functionReturn)> GetCustomerAsync(Guid _id, CancellationToken _ct = default);
        Task<(CustomerDto customer, IFunctionReturn functionReturn)> CreateCustomerAsync(HttpCustomerPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(CustomerDto customer, IFunctionReturn functionReturn)> UpdateCustomerAsync(Guid _id, HttpCustomerPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
