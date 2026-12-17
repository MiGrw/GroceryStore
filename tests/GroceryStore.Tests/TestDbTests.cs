using GroceryStore.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GroceryStore.Tests;

public class TestDbTests
{
    [Fact]
    public async Task Creates_database_and_can_query_users()
    {
        await using var testDb = new TestDb();

        var users = await testDb.Context.Users.ToListAsync();

        Assert.Empty(users);
    }
}
