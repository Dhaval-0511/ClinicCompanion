using Clinic.Application;
using Clinic.Domain;
using Clinic.Infrastructure;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Dapper;
using System.Text.Json;
public static class Operations
{
    public static void MapOps(this RouteGroupBuilder api, WebApplication app)
    {
        app.MapGet("/health", async (AppDbContext db, IDistributedCache cache, CancellationToken ct) =>
        {
            try
            {
                if (!await db.Database.CanConnectAsync(ct))
                    return Results.StatusCode(503);
                await cache.GetAsync("cars:health", ct);
                return Results.Ok(new
                {
                    status = "healthy",
                    cache = app.Configuration.GetConnectionString("Redis") != null ? "redis" : "memory"
                });
            }
            catch (Exception) { return Results.StatusCode(503); }
        }).AllowAnonymous();
        api.MapGet("/admin/logs", async ([AsParameters] Page page, IConfiguration cfg, CancellationToken ct) =>
        {
            var connection = cfg.GetConnectionString("Audit") ?? (app.Environment.IsDevelopment() ? cfg.GetConnectionString("Default") : null);
            if (connection == null)
                throw new Fault(503, "Configure the audit reader");
            await using var db = new NpgsqlConnection(connection);
            var sql = "select id,occurred_at as time,actor_id as actor,action,target_type as resource,outcome from audit.audit_events order by occurred_at desc,id limit @take offset @skip";
            var rows = await db.QueryAsync(new CommandDefinition(sql, new
            {
                take = page.PageSize,
                skip = page.Offset
            }, cancellationToken: ct));
            var total = await db.ExecuteScalarAsync<long>(new CommandDefinition("select count(*) from audit.audit_events", cancellationToken: ct));
            return new Paged(rows, page.PageNumber, page.PageSize, total);
        }).RequireAuthorization(p => p.RequireRole(Policy.Admin));
    }
    // Cache only the unfiltered first page of public directory data.
    public static async Task<IResult> Directory(string kind, DirectoryService svc, IDistributedCache cache, Page page, string? specialization, CancellationToken ct)
    {
        if ((kind != "doctors" && kind != "specializations") || specialization != null || page.Search != null || page.Sort != null || page.PageNumber != 1 || page.PageSize != 10)
            return Results.Ok(await svc.List(kind, page, specialization, ct));
        var key = "cars:directory:" + kind;
        var cached = await cache.GetAsync(key, ct);
        if (cached != null)
            return Results.Bytes(cached, "application/json");
        var rows = await svc.List(kind, page, specialization, ct);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(rows, JsonSerializerOptions.Web);
        await cache.SetAsync(key, bytes, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(kind == "doctors" ? 5 : 60) }, ct);
        return Results.Bytes(bytes, "application/json");
    }
    public static async Task Invalidate(HttpContext ctx, RequestDelegate next)
    {
        await next(ctx);
        if (ctx.Request.Method != "GET" && ctx.Response.StatusCode < 400 &&
            !ctx.Request.Path.StartsWithSegments("/api/v1/auth"))
        {
            var cache = ctx.RequestServices.GetRequiredService<IDistributedCache>();
            try
            {
                await cache.RemoveAsync("cars:directory:doctors", ctx.RequestAborted);
                await cache.RemoveAsync("cars:directory:specializations", ctx.RequestAborted);
            }
            catch (Exception) { ctx.RequestServices.GetRequiredService<ILogger<Program>>().LogWarning("Directory cache invalidation failed"); }
        }
    }
}