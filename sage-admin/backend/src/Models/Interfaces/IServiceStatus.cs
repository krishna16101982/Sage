using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ServiceStatus"/>.</summary>
    public interface IServiceStatus
    {
        string Status { get; set; }
        string Host { get; set; }
        string Project { get; set; }
        string ProjectVersion { get; set; }
        string PlatformVersion { get; set; }
        string Database { get; set; }
    }
}
