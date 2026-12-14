using System;
using System.Collections.Generic;
using System.Text.Json;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>A setting as the Settings screen shows it, with the limits used to check a new value.</summary>
    public class SettingDto : ISettingDto
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; }
        /// <summary>string, int, bool or json.</summary>
        public string ValueType { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Description { get; set; }
        public int? MinValue { get; set; }
        public int? MaxValue { get; set; }
        public int? MaxLength { get; set; }
        public string Pattern { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
        public string UpdatedByName { get; set; }
    }
}
