using Clinic.Application;
namespace Clinic.Infrastructure;

public sealed class ArchiveService(Store db, IFileStorage files)
{
    static readonly Dictionary<string, (string Table, string Kind)> Entities = new()
    {
        ["users"] = ("auth.users", "User"),
        ["doctors"] = ("clinic.doctors", "Doctor"),
        ["patients"] = ("clinic.patients", "Patient"),
        ["specializations"] = ("clinic.specializations", "Specialization"),
        ["appointments"] = ("clinic.appointments", "Appointment"),
        ["prescriptions"] = ("clinical.prescriptions", "Prescription"),
        ["records"] = ("clinical.medical_records", "MedicalRecord"),
        ["windows"] = ("clinic.work_windows", "Schedule"),
        ["time-off"] = ("clinic.time_off", "Schedule")
    };
    public Task<Paged> Deleted(Page page, CancellationToken ct) => db.Read(string.Join(" union all ", Entities.Select(x => $"select id,'{x.Key}' as entity,deleted_at as deleted from {x.Value.Table} where is_deleted")), null, page, ct, "deleted");
    public async Task Change(string entity, Guid id, bool restore, Actor actor, CancellationToken ct)
    {
        actor.Require(actor.Admin);
        if (!Entities.TryGetValue(entity, out var e))
            throw Fault.Missing();
        await using var tx = await db.Begin(ct);
        var args = new
        {
            id,
            by = actor.Id,
            restore
        };
        if (entity is "windows" or "time-off")
        {
            await db.Run($"select id from clinic.doctors where id=(select doctor_id from {e.Table} where id=@id) for update", args, ct);
        }
        if (!await db.One<bool>($"select exists(select id from {e.Table} where id=@id and is_deleted=@restore for update)", args, ct))
            throw Fault.Missing();
        var blocked = entity switch
        {
            "specializations" => "select 1 from clinic.doctors where specialization_id=@id and not is_deleted",
            "users" => "select 1 from clinic.doctors where user_id=@id union all select 1 from clinic.patients where user_id=@id",
            "doctors" or "patients" => $"select 1 from clinic.appointments where {(entity == "doctors" ? "doctor_id" : "patient_id")}=@id and status in ('Pending','Confirmed') and not is_deleted",
            "windows" => "select 1 from clinic.appointments a join clinic.work_windows w on a.doctor_id=w.doctor_id where w.id=@id and a.status in ('Pending','Confirmed') and a.starts_at>now() and not a.is_deleted",
            _ => null
        };
        if ((!restore || entity == "users") && blocked != null && await db.One<bool>($"select exists({blocked})", args, ct))
            throw new Fault(409, "Resolve dependencies or manage the linked profile first");
        if (entity == "users")
            actor.Require(id != actor.Id);
        if (restore)
        {
            if (entity == "prescriptions")
            {
                var key = await db.One<Guid>("select storage_key from clinical.prescriptions where id=@id", args, ct);
                if (!files.Exists(key))
                    throw new Fault(409, "Storage object unavailable");
            }
            var check = entity switch
            {
                "doctors" => "select 1 from clinic.doctors d join clinic.specializations s on d.specialization_id=s.id where d.id=@id and not s.is_deleted",
                "prescriptions" or "records" => $"select 1 from {e.Table} r join clinic.appointments a on a.id=r.appointment_id where r.id=@id and not a.is_deleted",
                "appointments" => "select 1 from clinic.appointments a join clinic.doctors d on d.id=a.doctor_id join clinic.patients p on p.id=a.patient_id where a.id=@id and not d.is_deleted and not p.is_deleted",
                "windows" or "time-off" => $"select 1 from {e.Table} w join clinic.doctors d on d.id=w.doctor_id where w.id=@id and not d.is_deleted",
                _ => null
            };
            if (check != null && !await db.One<bool>($"select exists({check})", args, ct))
                throw new Fault(409, "Restore the parent first");
            if (entity == "time-off" && await db.One<bool>("select exists(select 1 from clinic.time_off t join clinic.appointments a using(doctor_id) where t.id=@id and not a.is_deleted and a.status in ('Pending','Confirmed') and a.starts_at<t.ends_at and a.ends_at>t.starts_at)", args, ct))
                throw new Fault(409, "Time off conflicts with a visit");
        }
        const string change = "set is_deleted=not @restore, deleted_at=case when @restore then null else now() end, deleted_by=case when @restore then null else @by end,updated_by=@by";
        await db.Run($"update {e.Table} {change} where id=@id", args, ct);
        if (entity is "users" or "patients" or "doctors")
        {
            var uid = entity == "users" ? id : await db.Find<Guid?>($"select user_id from {e.Table} where id=@id", args, ct);
            if (uid != null)
            {
                if (entity != "users")
                    await db.Run($"update auth.users {change} where id=@uid", new
                    {
                        uid,
                        by = actor.Id,
                        restore
                    }, ct);
                await db.Run("update auth.refresh_tokens set revoked_at=now() where user_id=@uid and revoked_at is null", new
                {
                    uid
                }, ct);
            }
        }
        await db.Audit(actor.Id, restore ? "Restore" : "Archive", e.Kind, id, ct);
        await tx.CommitAsync(ct);
    }
}