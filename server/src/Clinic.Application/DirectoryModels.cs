namespace Clinic.Application;

public sealed record NewAccount(string FullName, string Email, string Phone, string Password, string Role, Guid? SpecializationId, string? LicenseNo, decimal Fee = 0)
{
    public Signup Credentials => new(FullName, Email, Password, Phone);
}
public sealed record DoctorEdit(Guid SpecializationId, string LicenseNo, decimal Fee);
public sealed record UserEdit(string FullName, string Phone);
public sealed record PatientEdit(string? WalkInName, string? WalkInPhone, DateOnly? DateOfBirth, string? Gender, string? BloodGroup, string? Allergies, string? EmergencyContactName, string? EmergencyContactPhone);
public sealed record SpecialtyEdit(string Name);
public sealed record Page(int PageNumber = 1, int PageSize = 10, string? Search = null, string? Sort = null)
{
    public int Offset
    {
        get
        {
            Fault.Check(PageNumber is > 0 and <= 1000000 && PageSize is > 0 and <= 50 && Search?.Length is not > 100, "Invalid page or search");
            return (PageNumber - 1) * PageSize;
        }
    }
}
public sealed record Paged(IEnumerable<dynamic> Items, int Page, int PageSize, long Total);