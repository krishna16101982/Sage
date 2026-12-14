using SageAdminApi.Models.Interfaces;
namespace SageAdminApi.Models.HttpPost
{
    public class HttpPermissionPutParams : IHttpPermissionPutParams
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
