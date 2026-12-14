using System;
using SageUserApi.Models;
using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models.HttpPost
{
    public class OrderContactParams : IOrderContactParams
    {
        public string Name { get; set; }
        public string Designation { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
    }
}
