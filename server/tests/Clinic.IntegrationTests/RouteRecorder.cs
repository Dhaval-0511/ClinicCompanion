using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Text.RegularExpressions;

// Record only successful HTTP methods and route templates. Never include input or IDs.
internal sealed class RouteRecorder(string directory) : IStartupFilter
{
    private static readonly object Gate = new();
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (ctx, proceed) =>
        {
            await proceed();
            if (ctx.Response.StatusCode is >= 200 and < 300 &&
                ctx.GetEndpoint() is RouteEndpoint route && route.RoutePattern.RawText is string template)
            {
                var path = Regex.Replace(template.TrimEnd('/'), ":guid}", "}");
                lock (Gate)
                    File.AppendAllText(Path.Combine(directory, "covered.txt"),
                        $"{ctx.Request.Method} {path}{Environment.NewLine}");
            }
        });
        next(app);
    };
}