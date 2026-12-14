using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageCommonLib.Models.Interfaces;
using SageUserApi.Models;

namespace SageUserApi.AppFunctions.Interfaces
{
    /// <summary>The State and City drop-downs (sign-in from Sage's own database): the lists of Admin Panel > Settings > States and cities.</summary>
    public interface IPlaceFunctions
    {
        /// <summary>The active states and union territories.</summary>
        Task<(List<PlaceOption> states, IFunctionReturn functionReturn)> GetStatesAsync(CancellationToken _ct = default);
        /// <summary>The active cities of one active state.</summary>
        Task<(List<PlaceOption> cities, IFunctionReturn functionReturn)> GetCitiesAsync(int _stateId, CancellationToken _ct = default);
    }
}
