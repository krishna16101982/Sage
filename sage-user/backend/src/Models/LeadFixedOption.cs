using System;
using System.Collections.Generic;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>A value of a fixed lead list (status, lead type).</summary>
    public class LeadFixedOption : ILeadFixedOption
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
