using SageAdminApi.Models.Interfaces;
namespace SageAdminApi.Models.HttpPost
{
    public class HttpPermissionPostParams : IHttpPermissionPostParams
    {
        public long ModuleId { get; set; }
        /// <summary>View, Add, Edit, Delete, Export, ... The code becomes Module.Action.</summary>
        public string Action { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
    }
}
