using SageCommonLib.Globals;

namespace SageCommonLib.Models.Interfaces
{
    public interface IPaginationParams
    {
        int Page { get; set; }
        int PageSize { get; set; }
        int Offset { get; }
        string SortBy { get; set; }
        string SortDirection { get; set; }
        int TotalRows { get; set; }
    }
}
