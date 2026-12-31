





using Clinic.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Serilog;

var b = WebApplication.CreateBuilder(args);
b.Host.UseSerilog((_, log) => log.MinimumLevel.Warning()
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Fatal)
    .WriteTo.Console());
var services = b.Services;
var config = b.Configuration;
var connection = config.GetConnectionString("Default") ?? throw new InvalidOperationException("Configure ConnectionStrings:Default");
services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connection).UseSnakeCaseNamingConvention());
services.AddScoped<Store>();
services.AddIdentityCore<Account>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 8;
    o.Lockout.MaxFailedAccessAttempts = 5;
}).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();
services.AddEndpointsApiExplorer();
services.AddSwaggerGen();
services.AddDataProtection();
AuthEndpoints.Configure(services, config);
Pipeline.Configure(services, config);
services.AddScoped<DirectoryService>();
services.AddScoped<ArchiveService>();
services.AddScoped<CalendarService>();
services.AddScoped<VisitService>();
services.AddSingleton<Clinic.Application.IFileStorage>(new LocalStorage(config["Storage:Root"] ?? Path.Combine(b.Environment.ContentRootPath, "uploads")));
services.AddScoped<ClinicalService>();
if (config.GetConnectionString("Redis") is string redis)
    services.AddStackExchangeRedisCache(o => o.Configuration = redis);
else
    services.AddDistributedMemoryCache();
services.AddProblemDetails();
var app = b.Build();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseStatusCodePages();
Pipeline.Use(app);
app.Use(Operations.Invalidate);
var api = app.MapGroup("/api/v1");

AuthEndpoints.Map(api);
api.MapDirectory();
api.MapVisits();
api.MapClinical();
Operations.MapOps(api, app);
await app.SeedAsync(CancellationToken.None);

app.Run();
public partial class Program
{
}