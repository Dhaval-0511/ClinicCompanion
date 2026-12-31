namespace Clinic.Domain;

public static class Policy
{
    public const string Patient = "Patient", Admin = "Admin", Doctor = "Doctor", Reception = "Receptionist";
    public static bool CanCancel(DateTimeOffset start, DateTimeOffset now) => start - now >= TimeSpan.FromHours(2);
    public static bool Transition(string from, string to) => (from, to) is ("Pending", "Confirmed" or "Cancelled") or ("Confirmed", "Completed" or "NoShow" or "Cancelled");
}