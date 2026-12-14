using System.Collections.Generic;
using System;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.CatalogModule"/>.</summary>
    public interface ICatalogModule
    {
        long Id { get; set; }
        string Name { get; set; }
    }
}
