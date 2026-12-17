using System.Security.Claims;
using GroceryStore.Models;
using GroceryStore.Services;

namespace GroceryStore.Tests;

public class UserClaimsTests
{
    [Fact]
    public void Create_builds_all_required_claims()
    {
        var user = new User
        {
            Id = 7,
            Email = "supplier@shop.local",
            Role = UserRole.Supplier,
            LastName = "Сидоров",
            FirstName = "Павел",
            MiddleName = "Андреевич"
        };

        var claims = UserClaims.Create(user).ToDictionary(x => x.Type, x => x.Value);

        Assert.Equal(5, claims.Count);
        Assert.Equal("7", claims[ClaimTypes.NameIdentifier]);
        Assert.Equal("supplier@shop.local", claims[ClaimTypes.Name]);
        Assert.Equal("supplier@shop.local", claims[ClaimTypes.Email]);
        Assert.Equal("Supplier", claims[ClaimTypes.Role]);
        Assert.Equal("Сидоров Павел Андреевич", claims[UserClaims.DisplayName]);
    }

    [Fact]
    public void Create_skips_empty_middle_name_in_display_name()
    {
        var user = new User
        {
            Id = 1,
            Email = "user@shop.local",
            Role = UserRole.Customer,
            LastName = "Иванов",
            FirstName = "Иван"
        };

        var claims = UserClaims.Create(user).ToDictionary(x => x.Type, x => x.Value);

        Assert.Equal("Иванов Иван", claims[UserClaims.DisplayName]);
    }
}
