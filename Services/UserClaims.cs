using System.Security.Claims;
using GroceryStore.Models;

namespace GroceryStore.Services;

public static class UserClaims
{
    public const string DisplayName = "DisplayName";

    public static List<Claim> Create(User user)
    {
        return new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(DisplayName, user.FullName)
        };
    }
}
