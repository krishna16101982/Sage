using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    public class HttpProductCategoryPutParams : IHttpProductCategoryPutParams
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
