namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpCityPostParams"/>.</summary>
    public interface IHttpCityPostParams
    {
        int StateId { get; set; }
        string Name { get; set; }
        bool IsActive { get; set; }
    }
}
