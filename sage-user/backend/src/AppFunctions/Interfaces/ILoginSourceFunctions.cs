using System.Threading;
using System.Threading.Tasks;

namespace SageUserApi.AppFunctions.Interfaces
{
    /// <summary>
    /// Where the User Panel signs in, searches companies and adds them: "Database" (Sage's own) or "CompanyApi" (i2k2).
    /// The Admin Panel setting Auth.LoginSource, unless the server's settings file sets AuthSettings:LoginSource.
    /// </summary>
    public interface ILoginSourceFunctions
    {
        /// <summary>Database or CompanyApi.</summary>
        Task<string> GetAsync(CancellationToken _ct = default);
        Task<bool> UsesCompanyApiAsync(CancellationToken _ct = default);
    }
}
