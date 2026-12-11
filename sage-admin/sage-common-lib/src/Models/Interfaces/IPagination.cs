using System.Collections.Generic;
using SageCommonLib.Models.Paging;

namespace SageCommonLib.Models.Interfaces
{
    public interface IPagination
    {
        PaginationParams GetPagingParams(HttpPaging _httpPaging, IEnumerable<string> _allowedSortColumns, string _defaultSortBy);
    }
}
