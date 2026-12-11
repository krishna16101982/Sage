using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.Models.Interfaces;
using SageUserApi.Models;

namespace SageUserApi.AppFunctions.Interfaces
{
    public interface ICatalogFunctions
    {
        /// <summary>Company rules for the sale page (maximum discount, backdating limit, sale number prefix).</summary>
        Task<SalesRules> GetSalesRulesAsync(CancellationToken _ct = default);
        /// <summary>
        /// Active categories > products > plans that can be sold (products without an active plan are left out). Seat prices
        /// are this financial year's, or _fiscalYear's (an order being edited keeps its order date's year).
        /// </summary>
        /// <summary>_orderForm: also products with no active plan yet (shown greyed) and open-price plans (price 0).</summary>
        Task<(List<CatalogCategory> catalog, IFunctionReturn functionReturn)> GetCatalogAsync(int? _fiscalYear = null, CancellationToken _ct = default, bool _orderForm = false);
    }
}
