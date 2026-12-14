using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    /// <summary>POST / PUT api/admin/places/states: one state or union territory.</summary>
    public class HttpStatePostParams : IHttpStatePostParams
    {
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
