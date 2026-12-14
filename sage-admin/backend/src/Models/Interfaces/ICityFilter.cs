namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.Filter.CityFilter"/>.</summary>
    public interface ICityFilter
    {
        int? StateId { get; set; }
        string Search { get; set; }
        string Status { get; set; }
    }
}
