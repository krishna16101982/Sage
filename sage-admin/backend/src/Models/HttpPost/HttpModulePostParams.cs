using SageAdminApi.Models.Interfaces;
namespace SageAdminApi.Models.HttpPost
{
    public class HttpModulePostParams : IHttpModulePostParams
    {
        /// <summary>Immutable once created: permission codes are derived from it.</summary>
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; }
        public int SortOrder { get; set; }
        /// <summary>Sidebar link such as /inventory; empty = not in the sidebar.</summary>
        public string MenuPath { get; set; }
    }
}
