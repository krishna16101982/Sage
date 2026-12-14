using System;
using SageUserApi.Models.Filter;
using SageUserApi.Models.HttpPost;
using SageUserApi.Models;

namespace SageUserApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageUserApi.Models.HttpPost.OrderContactParams"/>.</summary>
    public interface IOrderContactParams
    {
        string Name { get; set; }
        string Designation { get; set; }
        string Email { get; set; }
        string Phone { get; set; }
    }
}
