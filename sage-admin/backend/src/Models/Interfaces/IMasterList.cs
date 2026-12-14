using System.Collections.Generic;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.MasterList"/>.</summary>
    public interface IMasterList
    {
        string MasterType { get; set; }
        string Label { get; set; }
        List<MasterValueDto> Values { get; set; }
    }
}
