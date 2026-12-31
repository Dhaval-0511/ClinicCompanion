namespace Clinic.Application;

public sealed record Window(int IsoWeekday, TimeOnly OpensAt, TimeOnly ClosesAt, int SlotMinutes);
public sealed record Period(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
public sealed record Booking(Guid DoctorId, Guid? PatientId, DateTimeOffset StartTime, string? Reason);
public sealed record Move(DateTimeOffset StartTime, long Version);
public sealed record StatusChange(string Status, long Version);
public static class Schedule
{
    public static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
    public static DateTime Day(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Zone).Date;
    public static DateTime Utc(DateTime local) => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zone);
    public static void Validate(Window w)
    {
        Fault.Check(w.IsoWeekday is >= 1 and <= 7 && w.OpensAt < w.ClosesAt && w.SlotMinutes > 0 &&
           (w.ClosesAt - w.OpensAt).TotalMinutes >= w.SlotMinutes && w.OpensAt.Ticks % TimeSpan.TicksPerMinute == 0 && w.ClosesAt.Ticks % TimeSpan.TicksPerMinute == 0, "Invalid work window");
    }
}