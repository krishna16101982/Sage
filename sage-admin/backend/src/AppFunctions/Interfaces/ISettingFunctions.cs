using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SageAdminApi.Models;
using SageAdminApi.Models.HttpPost;
using SageCommonLib.Models.Interfaces;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface ISettingFunctions
    {
        Task<(List<SettingDto> settings, IFunctionReturn functionReturn)> GetSettingsAsync(CancellationToken _ct = default);
        Task<(SettingDto setting, IFunctionReturn functionReturn)> UpdateSettingAsync(string _key, HttpSettingPutParams _params, long? _actorUserId, string _ipAddress, CancellationToken _ct = default);
    }
}
