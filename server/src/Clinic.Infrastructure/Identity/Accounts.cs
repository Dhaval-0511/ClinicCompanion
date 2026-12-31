using Clinic.Application;
using Microsoft.AspNetCore.Identity;

namespace Clinic.Infrastructure;

public sealed class Accounts(UserManager<Account> users, Store store)
{
    public async Task<Account> Create(Signup data, string role, CancellationToken ct)
    {
        var email = Contact.Email(data.Email);
        var user = new Account { Id = Guid.NewGuid(), UserName = email, Email = email, FullName = Contact.Required(data.FullName), PhoneNumber = Contact.Phone(data.Phone) };
        Validate(await users.CreateAsync(user, Contact.Required(data.Password, 128) == data.Password ? data.Password : throw new Fault(400, "Remove surrounding password spaces")));
        Validate(await users.AddToRoleAsync(user, role));
        await store.Audit(null, "Create", "User", user.Id, ct);
        return user;
    }
    public static void Validate(IdentityResult result)
    {
        if (result.Succeeded)
            return;
        if (result.Errors.Any(x => x.Code.StartsWith("Duplicate")))
            throw new Fault(409, "Account already exists");
        throw new Fault(400, string.Join(" ", result.Errors.Select(x => x.Code)));
    }
    public async Task<Profile> Get(Account user)
    {
        var roles = await users.GetRolesAsync(user);
        if (roles.Count != 1)
            throw new Fault(403, "Account unavailable");
        return new(user.Id, user.FullName, user.Email!, roles.Single());
    }
    public async Task<Account> Authenticate(Login request)
    {
        var user = await users.FindByEmailAsync(Contact.Email(request.Email));
        if (user == null || await users.IsLockedOutAsync(user))
            throw Invalid();
        if (!await users.CheckPasswordAsync(user, request.Password ?? ""))
        {
            await users.AccessFailedAsync(user);
            throw Invalid();
        }
        await users.ResetAccessFailedCountAsync(user);
        return user;
    }
    public static Fault Invalid() => new(401, "Invalid credentials or expired session");
}