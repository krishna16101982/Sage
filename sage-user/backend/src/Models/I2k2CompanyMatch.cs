using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>GET api/user/customers/i2k2?search=: one company found in i2k2.</summary>
    public class I2k2CompanyMatch : II2k2CompanyMatch
    {
        public long I2k2CompanyId { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>The contact person (i2k2's client_name), to tell companies of the same name apart.</summary>
        public string ContactName { get; set; }
        /// <summary>The Sage company already linked to it, if any.</summary>
        public Guid? SageId { get; set; }
    }
}
