using System;
using System.Collections.Generic;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models
{
    /// <summary>One group plus its permission matrix: every active permission, and any inactive one the group still holds.</summary>
    public class GroupDetailDto : GroupDto, IGroupDetailDto
    {
        public List<GroupMatrixModule> Modules { get; set; } = new List<GroupMatrixModule>();
    }
}
