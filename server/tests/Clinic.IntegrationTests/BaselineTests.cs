using Microsoft.EntityFrameworkCore;
public class BaselineTests : ApiFixture
{
    [Fact]
    public async Task BaselineIsRepeatable()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(4, await db.Roles.CountAsync());
    }
}