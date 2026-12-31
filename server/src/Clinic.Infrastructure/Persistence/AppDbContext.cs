using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace Clinic.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<Account, IdentityRole<Guid>, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Account>().ToTable("users", "auth").HasQueryFilter(u => !u.IsDeleted);
        model.Entity<IdentityRole<Guid>>().ToTable("roles", "auth");
        model.Entity<IdentityUserRole<Guid>>().ToTable("user_roles", "auth");
        model.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins", "auth");
        model.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens", "auth");
        model.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims", "auth");
        model.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims", "auth");
    }
}