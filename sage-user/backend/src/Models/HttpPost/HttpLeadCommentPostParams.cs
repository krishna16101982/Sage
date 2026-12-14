using System;
using System.Collections.Generic;
using SageCommonLib.Models.Paging;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.HttpPost
{
    /// <summary>Body of POST api/user/leads/{id}/comments.</summary>
    public class HttpLeadCommentPostParams : IHttpLeadCommentPostParams
    {
        public string Comment { get; set; }
    }
}
