using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    /// <summary>POST / PUT api/admin/places/cities: one city of a state.</summary>
    public class HttpCityPostParams : IHttpCityPostParams
    {
        public int StateId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
