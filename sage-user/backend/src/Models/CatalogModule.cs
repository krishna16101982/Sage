using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>A Module / Solution of a product, e.g. Freshworks "IT Service".</summary>
    public class CatalogModule : ICatalogModule
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
