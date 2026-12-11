using SageUserApi.Models;

namespace SageUserApi.AppFunctions.Interfaces
{
    public interface ITokenFunctions
    {
        (string accessToken, int expiresInSeconds) CreateAccessToken(SalesUser _user);
    }
}
