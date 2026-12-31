using Clinic.Application;
using Clinic.Domain;
namespace Clinic.Infrastructure;

public sealed class VisitService(Store db, CalendarService calendar, Actor actor)
{
    const string Projection = """
 select a.id,a.doctor_id as "doctorId",a.patient_id as "patientId",du.full_name as doctor,
 coalesce(pu.full_name,p.walk_in_name) as patient,a.starts_at as "startTime",a.ends_at as "endTime",
 a.status,case when @clinical then a.reason end as reason,a.xmin::text::bigint as version
 from clinic.appointments a join clinic.doctors d on d.id=a.doctor_id
 join auth.users du on du.id=d.user_id join clinic.patients p on p.id=a.patient_id
 left join auth.users pu on pu.id=p.user_id where not a.is_deleted
 and (@staff or (@doctor and d.user_id=@uid) or (@patient and p.user_id=@uid))
 """;
    public Task<Paged> List(Page page, Guid? doctorId, DateOnly? date, string? status, CancellationToken ct)
    {
        var day = date.HasValue ? Schedule.Utc(date.Value.ToDateTime(TimeOnly.MinValue)) : (DateTime?)null;
        return db.Read(Projection + """
     
     and (@doctorId::uuid is null or a.doctor_id=@doctorId) and (@status::text is null or a.status=@status)
     and (@day::timestamptz is null or (a.starts_at>=@day and a.starts_at<@day+interval '24 hours'))
     and (du.full_name ilike @q or coalesce(pu.full_name,p.walk_in_name) ilike @q or a.status ilike @q)
     """, new
        {
            doctorId,
            day,
            status,
            clinical = actor.Doctor || actor.Patient,
            staff = actor.Admin || actor.Reception,
            doctor = actor.Doctor,
            patient = actor.Patient,
            uid = actor.Id
        }, page, ct, "startTime", ["startTime", "status", "doctor", "patient"]);
    }
    public async Task<object> Get(Guid id, CancellationToken ct) => await db.Find<dynamic>(Projection + " and a.id=@id",
       new
       {
           id,
           clinical = actor.Doctor || actor.Patient,
           staff = actor.Admin || actor.Reception,
           doctor = actor.Doctor,
           patient = actor.Patient,
           uid = actor.Id
       }, ct) ?? throw Fault.Missing();
    async Task<Slot> Available(Guid doctor, DateTimeOffset start, Guid? exclude, CancellationToken ct)
    {
        var slots = await calendar.Slots(doctor, Schedule.Day(start), exclude, ct);
        return slots.SingleOrDefault(x => x.StartTime == start.UtcDateTime) ?? throw new Fault(409, "Slot unavailable");
    }
    public async Task<Guid> Book(Booking input, CancellationToken ct)
    {
        actor.Require(!actor.Doctor);
        Fault.Check(input.Reason?.Length is not > 500, "Reason exceeds 500 characters");
        await using var tx = await db.Begin(ct);
        await calendar.Lock(input.DoctorId, ct);
        var patient = await db.Find<Guid?>("""
     select id from clinic.patients where not is_deleted and
     ((@self and user_id=@uid) or (not @self and id=@pid)) for update
     """, new
        {
            self = actor.Patient,
            uid = actor.Id,
            pid = input.PatientId
        }, ct) ?? throw Fault.Missing();
        actor.Require(!actor.Patient || input.PatientId == null || input.PatientId == patient);
        var slot = await Available(input.DoctorId, input.StartTime, null, ct);
        var id = await db.One<Guid>("""
     insert into clinic.appointments(doctor_id,patient_id,starts_at,ends_at,reason,created_by)
     values(@DoctorId,@patient,@StartTime,@EndTime,@Reason,@by) returning id
     """, new
        {
            input.DoctorId,
            patient,
            slot.StartTime,
            slot.EndTime,
            input.Reason,
            by = actor.Id
        }, ct);
        await db.Audit(actor.Id, "Book", "Appointment", id, ct);
        await tx.CommitAsync(ct);
        return id;
    }
    public async Task Change(Guid id, long version, DateTimeOffset? move, string? status, CancellationToken ct)
    {
        if (move != null)
            actor.Require(actor.Patient || actor.Reception);
        else if (status != "Cancelled")
            actor.Require(!actor.Patient);
        await using var tx = await db.Begin(ct);
        await Get(id, ct);
        var doctor = await db.One<Guid>("select doctor_id from clinic.appointments where id=@id", new
        {
            id
        }, ct);
        await calendar.Lock(doctor, ct);
        var current = await db.Find<Visit>("select status,starts_at as start,a.xmin::text::bigint as version from clinic.appointments a where id=@id and not is_deleted for update", new
        {
            id
        }, ct) ?? throw Fault.Missing();
        if (current.Version != version)
            throw new Fault(409, "Visit changed. Reload before editing.");
        if (move != null || status == "Cancelled")
            Fault.Check(Policy.CanCancel(current.Start, DateTimeOffset.UtcNow), "At least two hours are required");
        if (move != null)
        {
            Fault.Check(current.Status is "Pending" or "Confirmed", "Visit is closed");
            var slot = await Available(doctor, move.Value, id, ct);
            await db.Run("update clinic.appointments set starts_at=@StartTime,ends_at=@EndTime,updated_by=@by where id=@id", new
            {
                id,
                slot.StartTime,
                slot.EndTime,
                by = actor.Id
            }, ct);
        }
        else
        {
            Fault.Check(Policy.Transition(current.Status, status ?? ""), "Invalid status change");
            await db.Run("""
         update clinic.appointments set status=@status,updated_by=@by,
         cancelled_at=case when @status='Cancelled' then now() end,
         cancelled_by=case when @status='Cancelled' then @by end where id=@id
         """, new
            {
                id,
                status,
                by = actor.Id
            }, ct);
        }
        await db.Audit(actor.Id, move != null ? "Reschedule" : status == "Cancelled" ? "Cancel" : "StatusChange", "Appointment", id, ct);
        await tx.CommitAsync(ct);
    }
    private sealed record Visit(string Status, DateTime Start, long Version);
}