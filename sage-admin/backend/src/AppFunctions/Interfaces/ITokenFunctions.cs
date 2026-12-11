using SageAdminApi.Models;

namespace SageAdminApi.AppFunctions.Interfaces
{
    public interface ITokenFunctions
    {
        (string accessToken, int expiresInSeconds) CreateAccessToken(AdminUser _user);
    }
}
