using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageAdminApi.Models.Filter;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.Models.Interfaces;
using SageCommonLib.Models.Paging;

namespace SageAdminApi.AppFunctions.Interfaces
{
    /// <summary>States / union territories and their cities (Admin Panel > Settings > States and cities).</summary>
    public interface IPlaceFunctions
    {
        Task<(List<StateDto> states, IFunctionReturn functionReturn)> GetStatesAsync(CancellationToken _ct = default);
        /// <summary>Adds (_id null) or changes one state.</summary>
        Task<(StateDto state, IFunctionReturn functionReturn)> SaveStateAsync(int? _id, HttpStatePostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
        Task<(PagedResult<CityDto> result, IFunctionReturn functionReturn)> GetCitiesAsync(CityFilter _filter, CancellationToken _ct = default);
        /// <summary>Adds (_id null) or changes one city.</summary>
        Task<(CityDto city, IFunctionReturn functionReturn)> SaveCityAsync(int? _id, HttpCityPostParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
