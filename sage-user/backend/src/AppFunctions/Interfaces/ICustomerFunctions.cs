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
    public interface ICustomerFunctions
    {
        Task<(PagedResult<CustomerDto> result, IFunctionReturn functionReturn)> GetCustomersAsync(CustomerFilter _filter, CancellationToken _ct = default);
        /// <summary>The company page's drop-downs (lists and sales users).</summary>
        Task<(SageCommonLib.Models.CompanyOptions options, IFunctionReturn functionReturn)> GetOptionsAsync(CancellationToken _ct = default);
        Task<(CustomerDto customer, IFunctionReturn functionReturn)> GetCustomerAsync(Guid _id, CancellationToken _ct = default);
        Task<(CustomerDto customer, IFunctionReturn functionReturn)> CreateCustomerAsync(HttpCustomerPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        /// <summary>Changes a company's contact, GSTIN and address; the name stays as it is.</summary>
        Task<(CustomerDto customer, IFunctionReturn functionReturn)> UpdateCustomerAsync(Guid _id, HttpCustomerPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
        /// <summary>Sign-in through i2k2: companies found in i2k2 (companyDetails.php), each with its Sage company if linked.</summary>
        Task<(System.Collections.Generic.List<I2k2CompanyMatch> companies, IFunctionReturn functionReturn)> SearchI2k2Async(string _search, string _cityId, SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>Sign-in through i2k2: one i2k2 company's details (getCompanyListDetails.php), to fill a form.</summary>
        Task<(I2k2CompanyDetails company, IFunctionReturn functionReturn)> GetI2k2CompanyAsync(long _i2k2CompanyId, SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>
        /// Sign-in through i2k2: the Sage company for an i2k2 company (found, linked, or added to Sage). With the lead form's
        /// details (_params), they are saved on it and the old ones kept in dbo.CustomerDetailHistory.
        /// </summary>
        Task<(CustomerDto customer, IFunctionReturn functionReturn)> UseI2k2CompanyAsync(long _i2k2CompanyId, HttpI2k2CompanyPostParams _params, SalesUserContext _user, string _ipAddress, CancellationToken _ct = default);
    }
}
