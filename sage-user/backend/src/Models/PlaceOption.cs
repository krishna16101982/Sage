using SageUserApi.Models.Interfaces;

namespace SageUserApi.Models
{
    /// <summary>One value of the State or City drop-down (dbo.States / dbo.Cities, DDL 059).</summary>
    public class PlaceOption : IPlaceOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
