using SageCommonLib.Globals;

namespace SageCommonLib.Models.Interfaces
{
    public interface IHttpPaging
    {
        int Page { get; set; }
        int PageSize { get; set; }
        string SortBy { get; set; }
        string SortDirection { get; set; }
    }
}
