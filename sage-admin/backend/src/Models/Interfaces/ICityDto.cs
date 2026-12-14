using System;

namespace SageAdminApi.Models.Interfaces
{
    /// <summary>The fields of <see cref="SageAdminApi.Models.CityDto"/>.</summary>
    public interface ICityDto
    {
        int Id { get; set; }
        int StateId { get; set; }
        string StateName { get; set; }
        bool StateIsActive { get; set; }
        string Name { get; set; }
        bool IsActive { get; set; }
        int UsedBy { get; set; }
        DateTime? UpdatedAtUtc { get; set; }
    }
}
