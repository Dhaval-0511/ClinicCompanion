using Clinic.Application;
namespace Clinic.Infrastructure;

public sealed class CalendarService(Store db)
{
    public async Task Lock(Guid doctor, CancellationToken ct)
    {
        if (await db.Find<Guid?>("select id from clinic.doctors where id=@doctor and not is_deleted for update", new
        {
            doctor
        }, ct) == null)
            throw Fault.Missing();
    }
    public async Task<Guid> Add(Guid doctor, Window? w, Period? leave, Actor actor, CancellationToken ct)
    {
        actor.Require(actor.Admin);
        await using var tx = await db.Begin(ct);
        await Lock(doctor, ct);
        Guid id;
        if (w != null)
        {
            Schedule.Validate(w);
            id = await db.One<Guid>("""
        insert into clinic.work_windows(doctor_id,iso_weekday,opens_at,closes_at,slot_minutes,created_by)
        values(@doctor,@IsoWeekday,@opens,@closes,@SlotMinutes,@by) returning id
        """, new
            {
                doctor,
                w.IsoWeekday,
                opens = w.OpensAt.ToTimeSpan(),
                closes = w.ClosesAt.ToTimeSpan(),
                w.SlotMinutes,
                by = actor.Id
            }, ct);
        }
        else
        {
            var start = leave!.StartsAt.UtcDateTime;
            var end = leave.EndsAt.UtcDateTime;
            Fault.Check(start < end, "Invalid leave interval");
            if (await db.One<bool>("select exists(select 1 from clinic.appointments where doctor_id=@doctor and not is_deleted and status in ('Pending','Confirmed') and starts_at<@end and ends_at>@start)", new
            {
                doctor,
                start,
                end
            }, ct))
                throw new Fault(409, "Resolve visits before adding leave");
            id = await db.One<Guid>("insert into clinic.time_off(doctor_id,starts_at,ends_at,created_by) values(@doctor,@start,@end,@by) returning id", new
            {
                doctor,
                start,
                end,
                by = actor.Id
            }, ct);
        }
        await db.Audit(actor.Id, "Create", "Schedule", id, ct);
        await tx.CommitAsync(ct);
        return id;
    }
    public Task<Paged> Hours(Guid id, bool leave, Page page, Actor actor, CancellationToken ct)
    {
        actor.Require(actor.Admin);
        var sql = leave ? "select id,starts_at as start,ends_at as finish from clinic.time_off" : "select id,iso_weekday as weekday,opens_at::text as start,closes_at::text as finish,slot_minutes as minutes from clinic.work_windows";
        return db.Read(sql + " where doctor_id=@id and not is_deleted", new
        {
            id
        }, page, ct, "start");
    }
    public async Task<IEnumerable<Slot>> Slots(Guid doctor, DateTime localDay, Guid? exclude, CancellationToken ct)
    {
        if (!await db.One<bool>("select exists(select 1 from clinic.doctors where id=@doctor and not is_deleted)", new
        {
            doctor
        }, ct))
            throw Fault.Missing();
        var midnight = Schedule.Utc(localDay);
        var weekday = (int)localDay.DayOfWeek == 0 ? 7 : (int)localDay.DayOfWeek;
        return await db.List<Slot>("""
      with slots as (
        select s as start_time,s+make_interval(mins=>w.slot_minutes) as end_time
        from clinic.work_windows w cross join lateral generate_series(
          @midnight::timestamptz+(w.opens_at-time '00:00'),
          @midnight::timestamptz+(w.closes_at-time '00:00')-make_interval(mins=>w.slot_minutes),
          make_interval(mins=>w.slot_minutes)) s
        where w.doctor_id=@doctor and w.iso_weekday=@weekday and not w.is_deleted)
      select start_time as "StartTime",end_time as "EndTime" from slots
      where start_time>clock_timestamp()
      and not exists(select 1 from clinic.time_off where doctor_id=@doctor and not is_deleted and starts_at<end_time and ends_at>start_time)
      and not exists(select 1 from clinic.appointments where doctor_id=@doctor and not is_deleted and status<>'Cancelled'
        and id is distinct from @exclude::uuid and starts_at<end_time and ends_at>start_time)
      order by start_time
      """, new
        {
            midnight,
            doctor,
            weekday,
            exclude
        }, ct);
    }
}
public sealed record Slot(DateTime StartTime, DateTime EndTime);