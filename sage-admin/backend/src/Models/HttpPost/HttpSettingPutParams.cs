using System;
using System.Collections.Generic;
using System.Text.Json;
using SageCommonLib.Models.Paging;
using SageAdminApi.Models.Interfaces;

namespace SageAdminApi.Models.HttpPost
{
    /// <summary>Body of PUT api/admin/settings/{key}.</summary>
    public class HttpSettingPutParams : IHttpSettingPutParams
    {
        public string Value { get; set; }
    }
}
