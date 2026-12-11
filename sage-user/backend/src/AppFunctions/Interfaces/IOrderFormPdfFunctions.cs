using System;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.Models.Interfaces;
using SageUserApi.Models;
using SageUserApi.Models.HttpPost;

namespace SageUserApi.AppFunctions.Interfaces
{
    /// <summary>The New order form: lists and defaults, saving an order, its details for a sale.</summary>
    /// <summary>The order form PDF, saved by order number (see OrderFormPdfSettings).</summary>
    public interface IOrderFormPdfFunctions
    {
        /// <summary>
        /// Makes and saves the PDF of a just-saved order; failures are logged, not thrown. _user (who saved it): with
        /// i2k2 sign-in, the order's POC is kept from their i2k2 login the first time.
        /// </summary>
        Task CreateAsync(Guid _saleId, SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>The saved PDF (made now if missing) of an order the user may see.</summary>
        Task<(OrderFormPdfFile file, IFunctionReturn functionReturn)> GetAsync(Guid _saleId, SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>The saved order as a Word file, made now.</summary>
        Task<(OrderFormPdfFile file, IFunctionReturn functionReturn)> GetWordAsync(Guid _saleId, SalesUserContext _user, CancellationToken _ct = default);
        /// <summary>The order form as filled in on the page (not saved), as a PDF or Word file.</summary>
        Task<(OrderFormPdfFile file, IFunctionReturn functionReturn)> PreviewAsync(HttpOrderFormPreviewParams _params, string _format, SalesUserContext _user, CancellationToken _ct = default);
    }
}
