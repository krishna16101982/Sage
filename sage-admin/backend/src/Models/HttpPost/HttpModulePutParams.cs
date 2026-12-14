using SageAdminApi.Models.Interfaces;
namespace SageAdminApi.Models.HttpPost
{
    public class HttpModulePutParams : IHttpModulePutParams
    {
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        /// <summary>Sidebar link. Not sent (null) = keep the current link; empty string = remove it from the sidebar.</summary>
        public string MenuPath { get; set; }
    }
}
