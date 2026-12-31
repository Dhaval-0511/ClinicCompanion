using Microsoft.AspNetCore.Identity;
namespace Clinic.Infrastructure;

public sealed class Account : IdentityUser<Guid>
{
    public string FullName { get; set; } = "";
    public bool IsDeleted
    {
        get; set;
    }
    public DateTimeOffset? DeletedAt
    {
        get; set;
    }
    public Guid? DeletedBy
    {
        get; set;
    }
}