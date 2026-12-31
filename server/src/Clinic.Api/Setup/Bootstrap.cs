using Clinic.Application;
using Clinic.Domain;
using Clinic.Infrastructure;

public static class Bootstrap
{
    public static async Task SeedAsync(this WebApplication app, CancellationToken ct)
    {
        var config = app.Configuration;
        if (config["Seed:AdminEmail"] is not string email)
            return;
        if (!app.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(config["Seed:Phone"]))
            throw new InvalidOperationException("Provide the admin phone number.");
        var password = config["Seed:Password"] ?? throw new InvalidOperationException("Set seed password");
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Store>();
        var accounts = scope.ServiceProvider.GetRequiredService<Accounts>();

        await using var transaction = await db.Begin(ct);
        await db.Run("select pg_advisory_xact_lock(97142202)", null, ct);
        // Do not assign a role to an existing user or reset their password.
        if (await db.One<bool>("select exists(select from auth.users where normalized_email=@email)", new
        {
            email = email.ToUpperInvariant()
        }, ct))
            return;
        var owner = await accounts.Create(new("Clinic Administrator", email, password, config["Seed:Phone"] ?? "9876543210"), Policy.Admin, ct);
        if (app.Environment.IsDevelopment() && config.GetValue<bool>("Seed:Fixtures"))
        {
            var dir = scope.ServiceProvider.GetRequiredService<Accounts>();
            await dir.Create(new("Priya Desai", "reception@example.test", password, "9876543210"), Policy.Reception, ct);
            var names = new[] { "Dr. Ananya Shah", "Dr. Rohan Mehta", "Dr. Neha Patel", "Aarav Sharma", "Asha Patel", "Ravi Sen", "Aditya Roy", "Nina Rao" };
            var profiles = new List<Guid>();
            for (var i = 0; i < names.Length; i++)
            {
                var login = i < 3 ? $"doctor{i + 1}" : $"patient{i - 2}";
                var account = await accounts.Create(new(names[i], login + "@example.test", password, "9876543210"), i < 3 ? Policy.Doctor : Policy.Patient, ct);
                var args = new
                {
                    uid = account.Id,
                    by = owner.Id,
                    license = "DEMO-" + i,
                    fee = new[] { 800, 500, 700 }[i % 3],
                    spec = Guid.Parse("00000000-0000-4000-8000-00000000001" + (i % 3 + 1))
                };
                var id = await db.One<Guid>(i < 3 ?
                 "insert into clinic.doctors(user_id,specialization_id,license_no,fee,created_by) values(@uid,@spec,@license,@fee,@by) returning id" :
                 "insert into clinic.patients(user_id,created_by) values(@uid,@by) returning id", args, ct);
                profiles.Add(id);
                if (i < 3)
                    await db.Run("insert into clinic.work_windows(doctor_id,iso_weekday,opens_at,closes_at,slot_minutes,created_by) select @id,n,'09:00','17:00',30,@by from generate_series(1,7) n", new
                    {
                        id,
                        by = owner.Id
                    }, ct);
            }
            for (int i = 0; i < 2; i++)
            {
                var start = Schedule.Utc(Schedule.Day(DateTimeOffset.UtcNow).AddDays(2 + i * 4).AddHours(i == 0 ? 10.5 : 14));
                var visit = await db.One<Guid>("insert into clinic.appointments(doctor_id,patient_id,starts_at,ends_at,reason,created_by) values(@doc,@patient,@start,@start+interval '30 minutes','Routine visit',@by) returning id", new
                {
                    doc = profiles[i],
                    patient = profiles[3],
                    start,
                    by = owner.Id
                }, ct);
                if (i == 0)
                    await db.Run("update clinic.appointments set status='Confirmed',updated_by=@by where id=@visit", new
                    {
                        visit,
                        by = owner.Id
                    }, ct);
            }
        }
        await transaction.CommitAsync(ct);
    }
}