namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.HttpPost.HttpStatePostParams"/>.</summary>
    public interface IHttpStatePostParams
    {
        string Name { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
    }
}
