global using Xunit;
global using Microsoft.AspNetCore.Mvc.Testing;
global using Microsoft.Extensions.DependencyInjection;
global using Clinic.Infrastructure;
global using System.Net.Http.Json;
global using System.Net;
global using System.Text.Json;
using Microsoft.EntityFrameworkCore;
// Run web hosts one at a time. The booking race still uses two concurrent HTTP calls.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
public class DatabaseTests
{
    [Fact]
    public async Task RealPostgres()
    {
        using var host = new ApiFixture();
        using var client = host.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(4, await db.Roles.CountAsync());
        await db.Users.AsNoTracking().Take(1).ToListAsync();
        var store = scope.ServiceProvider.GetRequiredService<Store>();
        Assert.Equal(5, await store.One<int>("select count(*) from clinic.specializations where not is_deleted and id::text like '00000000-0000-4000-8000-00000000001%'", null, default));
    }
}