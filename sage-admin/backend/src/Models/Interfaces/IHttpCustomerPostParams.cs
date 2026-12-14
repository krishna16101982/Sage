using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpCustomerPostParams"/>.</summary>
    public interface IHttpCustomerPostParams
    {
        string Name { get; set; }
        string ContactPerson { get; set; }
        string ContactDesignation { get; set; }
        string Email { get; set; }
        string Phone { get; set; }
        string Gstin { get; set; }
        string Address { get; set; }
        string City { get; set; }
        string State { get; set; }
        string Country { get; set; }
    }
}
