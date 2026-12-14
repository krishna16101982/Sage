using System.Collections.Generic;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.ProductWordingSection"/>.</summary>
    public interface IProductWordingSection
    {
        string Key { get; set; }
        string Label { get; set; }
        string Value { get; set; }
        string Standard { get; set; }
    }
}
