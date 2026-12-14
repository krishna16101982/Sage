using System.Collections.Generic;
using System.Text.Json;
using System;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageAdminApi.Models;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.SettingDto"/>.</summary>
    public interface ISettingDto
    {
        string Key { get; set; }
        string Value { get; set; }
        string ValueType { get; set; }
        string Category { get; set; }
        string Label { get; set; }
        string Description { get; set; }
        int? MinValue { get; set; }
        int? MaxValue { get; set; }
        int? MaxLength { get; set; }
        string Pattern { get; set; }
        DateTime? UpdatedAtUtc { get; set; }
        string UpdatedByName { get; set; }
    }
}
