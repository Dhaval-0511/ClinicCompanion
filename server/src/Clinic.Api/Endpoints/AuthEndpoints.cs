using Clinic.Application;
using Clinic.Domain;
using Clinic.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Security.Claims;
using System.Security.Cryptography;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Net.Mail;
using System.Net;

public sealed record AuthResponse(string AccessToken, int ExpiresIn, Profile User);
public sealed record Session(Guid Id, Guid UserId, Guid FamilyId, DateTime? RevokedAt, DateTime ExpiresAt);
public sealed class AuthEndpoints(Store store, Accounts accounts, UserManager<Account> users, IConfiguration cfg, IWebHostEnvironment env, SigningCredentials creds)
{
    const string Cookie = "cars_refresh";
    static byte[] Hash(string raw) => SHA256.HashData(Encoding.UTF8.GetBytes(raw));
    static Guid Claim(ClaimsPrincipal p, string key) => Guid.Parse(p.FindFirstValue(key)!);
    public static void Configure(IServiceCollection services, IConfiguration cfg)
    {
        var secret = cfg["Jwt:Key"] ?? "";
        if (Encoding.UTF8.GetByteCount(secret) < 32)
            throw new InvalidOperationException("Set Jwt:Key to a random secret of at least 32 bytes");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        services.AddSingleton(new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        services.AddScoped<Accounts>();
        services.AddScoped<AuthEndpoints>();
        services.AddHttpContextAccessor();
        services.AddScoped(sp =>
        {
            var p = sp.GetRequiredService<IHttpContextAccessor>().HttpContext!.User;
            return new Actor(Claim(p, "sub"), p.FindFirstValue("role")!);
        });
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(15));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.TokenValidationParameters = new()
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidIssuer = "cars",
                ValidAudience = "clinic",
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(10),
                RoleClaimType = "role",
                NameClaimType = "sub"
            };
            o.Events = new()
            {
                OnTokenValidated = async ctx =>
                {
                    var p = ctx.Principal!;
                    var db = ctx.HttpContext.RequestServices.GetRequiredService<Store>();
                    var live = await db.One<bool>("""
              select exists(select 1 from auth.refresh_tokens t join auth.users u on u.id=t.user_id
              join auth.user_roles ur on ur.user_id=u.id join auth.roles r on r.id=ur.role_id
              where t.id=@sid and t.user_id=@uid and not u.is_deleted and r.name=@role and
              t.revoked_at is null and t.expires_at>now())
              """, new
                    {
                        sid = Claim(p, "sid"),
                        uid = Claim(p, "sub"),
                        role = p.FindFirstValue("role")
                    }, ctx.HttpContext.RequestAborted);
                    if (!live)
                        ctx.Fail("Session expired");
                }
            };
        });
        services.AddAuthorizationBuilder().SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    }
    public static void Map(RouteGroupBuilder api)
    {
        var group = api.MapGroup("/auth").WithTags("Authentication");
        var open = group.MapGroup("").AllowAnonymous().RequireRateLimiting("auth");
        open.MapPost("/register", (Signup data, AuthEndpoints service, HttpContext ctx, CancellationToken ct) => service.Register(data, ctx, ct));
        open.MapPost("/login", (Login data, AuthEndpoints service, HttpContext ctx, CancellationToken ct) => service.LoginUser(data, ctx, ct));
        open.MapPost("/refresh", (AuthEndpoints service, HttpContext ctx, CancellationToken ct) => service.Rotate(ctx, ct));
        group.MapPost("/logout", (AuthEndpoints service, HttpContext ctx, CancellationToken ct) => service.Logout(ctx, ct)).AllowAnonymous();
        group.MapGet("/me", async (Actor actor, UserManager<Account> users, Accounts accounts) => await accounts.Get(await users.FindByIdAsync(actor.Id.ToString()) ?? throw Accounts.Invalid()));
        open.MapPost("/forgot-password", (Recovery data, AuthEndpoints service, CancellationToken ct) => service.Forgot(data, ct));
        open.MapPost("/reset-password", (Reset data, AuthEndpoints service, CancellationToken ct) => service.Change(data, ct));
    }
    async Task<IResult> Register(Signup input, HttpContext ctx, CancellationToken ct)
    {
        await using var tx = await store.Begin(ct);
        var user = await accounts.Create(input, Policy.Patient, ct);
        await store.Run("insert into clinic.patients(user_id,created_by) values(@id,@id)", new
        {
            user.Id
        }, ct);
        var auth = await Issue(ctx, user, null, ct);
        await tx.CommitAsync(ct);
        return Results.Created("/api/v1/auth/me", auth);
    }
    async Task<AuthResponse> LoginUser(Login input, HttpContext ctx, CancellationToken ct)
    {
        var user = await accounts.Authenticate(input);
        await using var tx = await store.Begin(ct);
        var result = await Issue(ctx, user, null, ct);
        await tx.CommitAsync(ct);
        return result;
    }
    async Task<AuthResponse> Issue(HttpContext ctx, Account user, Session? old, CancellationToken ct)
    {
        var profile = await accounts.Get(user);
        var raw = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(48));
        var sid = Guid.NewGuid();
        var family = old?.FamilyId ?? Guid.NewGuid();
        await store.Run("""
      insert into auth.refresh_tokens(id,user_id,family_id,token_hash,expires_at)
      values(@sid,@uid,@family,@hash,now()+interval '7 days')
      """, new
        {
            sid,
            uid = user.Id,
            family,
            hash = Hash(raw)
        }, ct);
        if (old != null)
            await store.Run("update auth.refresh_tokens set replaced_by_id=@sid where id=@id", new
            {
                sid,
                old.Id
            }, ct);
        await store.Audit(user.Id, old == null ? "Login" : "Refresh", "Session", sid, ct);
        var jwt = new JwtSecurityToken("cars", "clinic", [new("sub", user.Id.ToString()), new("role", profile.Role), new("sid", sid.ToString())], expires: DateTime.UtcNow.AddMinutes(15), signingCredentials: creds);
        ctx.Response.Cookies.Append(Cookie, raw, new CookieOptions { HttpOnly = true, Secure = !env.IsDevelopment() || ctx.Request.IsHttps, SameSite = SameSiteMode.Strict, Path = "/api/v1/auth", MaxAge = TimeSpan.FromDays(7) });
        return new(new JwtSecurityTokenHandler().WriteToken(jwt), 900, profile);
    }
    static string? Read(HttpContext ctx)
    {
        if (ctx.Request.Headers["X-CARS"] != "1")
            throw new Fault(403, "Missing request header");
        return ctx.Request.Cookies[Cookie];
    }
    async Task<AuthResponse> Rotate(HttpContext ctx, CancellationToken ct)
    {
        var hash = Hash(Read(ctx) ?? throw Accounts.Invalid());
        await using var tx = await store.Begin(ct);
        var old = await store.Find<Session>("select id,user_id as UserId,family_id as FamilyId,revoked_at as RevokedAt,expires_at as ExpiresAt from auth.refresh_tokens where token_hash=@hash for update", new
        {
            hash
        }, ct) ?? throw Accounts.Invalid();
        if (old.RevokedAt != null || old.ExpiresAt <= DateTime.UtcNow)
        {
            await store.Run("update auth.refresh_tokens set revoked_at=now() where family_id=@FamilyId and revoked_at is null", old, ct);
            await tx.CommitAsync(ct);
            throw Accounts.Invalid();
        }
        await store.Run("update auth.refresh_tokens set revoked_at=now() where id=@Id", old, ct);
        var user = await users.FindByIdAsync(old.UserId.ToString()) ?? throw Accounts.Invalid();
        var auth = await Issue(ctx, user, old, ct);
        await tx.CommitAsync(ct);
        return auth;
    }
    async Task<IResult> Logout(HttpContext ctx, CancellationToken ct)
    {
        if (Read(ctx) is string raw)
            await store.Run("update auth.refresh_tokens set revoked_at=now() where revoked_at is null and family_id=(select family_id from auth.refresh_tokens where token_hash=@hash)", new
            {
                hash = Hash(raw)
            }, ct);
        ctx.Response.Cookies.Delete(Cookie, new CookieOptions { Path = "/api/v1/auth" });
        return Results.NoContent();
    }
    async Task<IResult> Forgot(Recovery input, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(Contact.Email(input.Email));
        if (user != null)
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var link = cfg["Clinic:Origin"] + "/reset-password#id=" + user.Id + "&token=" + Uri.EscapeDataString(token);
            using var message = new MailMessage(cfg["Mail:From"] ?? "clinic@example.invalid", user.Email!, "CARS password reset", "Open within 15 minutes:\n" + link);
            using var smtp = new SmtpClient();
            if (env.IsDevelopment() && cfg["Mail:Pickup"] is string path)
            {
                Directory.CreateDirectory(path);
                smtp.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
                smtp.PickupDirectoryLocation = path;
            }
            else
            {
                smtp.Host = cfg["Mail:Host"] ?? throw new InvalidOperationException("SMTP unavailable");
                smtp.Port = cfg.GetValue("Mail:Port", 587);
                smtp.EnableSsl = true;
                smtp.Credentials = new NetworkCredential(cfg["Mail:User"], cfg["Mail:Password"]);
            }
            await smtp.SendMailAsync(message, ct);
        }
        return Results.Accepted();
    }
    async Task<IResult> Change(Reset input, CancellationToken ct)
    {
        await using var tx = await store.Begin(ct);
        var user = await users.FindByIdAsync(input.UserId.ToString()) ?? throw new Fault(400, "Invalid reset link");
        Fault.Check(input.Password == Contact.Required(input.Password, 128), "Remove surrounding password spaces");
        Accounts.Validate(await users.ResetPasswordAsync(user, Contact.Required(input.Token, 4096), input.Password));
        Accounts.Validate(await users.SetLockoutEndDateAsync(user, null));
        Accounts.Validate(await users.ResetAccessFailedCountAsync(user));
        await store.Run("update auth.refresh_tokens set revoked_at=now() where user_id=@id and revoked_at is null", new
        {
            user.Id
        }, ct);
        await store.Audit(user.Id, "Reset", "User", user.Id, ct);
        await tx.CommitAsync(ct);
        return Results.NoContent();
    }
}