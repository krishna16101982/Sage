using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>The order-form lists, each with its values in order.</summary>
    public class MasterList : IMasterList
    {
        public string MasterType { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public List<MasterValueDto> Values { get; set; } = new List<MasterValueDto>();
    }
}
