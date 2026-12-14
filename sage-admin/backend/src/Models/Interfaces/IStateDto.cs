using System;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.StateDto"/>.</summary>
    public interface IStateDto
    {
        int Id { get; set; }
        string Name { get; set; }
        int SortOrder { get; set; }
        bool IsActive { get; set; }
        int CityCount { get; set; }
        int ActiveCityCount { get; set; }
        int UsedBy { get; set; }
        DateTime? UpdatedAtUtc { get; set; }
    }
}
