using Clinic.Application;
using Clinic.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Npgsql;
public static class Pipeline
{
    public static void Configure(IServiceCollection s, IConfiguration cfg)
    {
        var origin = cfg["Clinic:Origin"] ?? throw new InvalidOperationException("Set Clinic:Origin");
        s.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origin).AllowCredentials().AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("Retry-After", "X-Correlation-ID")));
        s.AddRateLimiter(o =>
        {
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(c => Limit(c, 100));
            o.AddPolicy("auth", c => Limit(c, 5));
            o.AddPolicy("upload", c => Limit(c, 10, true));
            o.OnRejected = async (ctx, ct) =>
            {
                ctx.HttpContext.Response.Headers.RetryAfter = "60";
                await Results.Problem(statusCode: 429, title: "Too many requests").ExecuteAsync(ctx.HttpContext);
            };
        });
    }
    static RateLimitPartition<string> Limit(HttpContext c, int count, bool user = false) =>
    RateLimitPartition.GetFixedWindowLimiter((user ? c.User.FindFirst("sub")?.Value : null) ?? c.Connection.RemoteIpAddress?.ToString() ?? "local",
    _ => new FixedWindowRateLimiterOptions { PermitLimit = count, Window = TimeSpan.FromMinutes(1) });
    public static void Use(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }
        app.UseCors();
        app.Use(async (ctx, next) =>
        {
            var trace = ctx.RequestServices.GetRequiredService<Store>().Trace;
            ctx.Response.Headers["X-Correlation-ID"] = trace.ToString();
            ctx.Response.Headers.CacheControl = "no-store";
            ctx.Response.Headers.XContentTypeOptions = "nosniff";
            try
            {
                await next();
            }
            catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested) { }
            catch (Exception e) when (!ctx.Response.HasStarted)
            {
                var f = e.GetBaseException() switch
                {
                    Fault domain => domain,
                    PostgresException { SqlState: "23P01" or "23505" or "23503" or "40001" or "40P01" } => new Fault(409, "Conflict with an existing or changed resource"),
                    PostgresException { SqlState: "23514" or "23502" or "22001" or "22003" } => new Fault(400, "Invalid field value"),
                    BadHttpRequestException bad => new Fault(bad.StatusCode, "Invalid request"),
                    _ => new Fault(500, "Unable to complete the request")
                };
                if (f.Status >= 500)
                    app.Logger.LogError("Request {Trace} failed with {Error}", trace, e.GetBaseException().GetType().Name);
                await Results.Problem(statusCode: f.Status, title: f.Message, extensions: new Dictionary<string, object?> { { "traceId", trace } }).ExecuteAsync(ctx);
            }
        });
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
    }
}