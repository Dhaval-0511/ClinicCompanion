using Clinic.Domain;
namespace Clinic.Application;

public sealed record Actor(Guid Id, string Role)
{
    public bool Admin => Role == Policy.Admin;
    public bool Doctor => Role == Policy.Doctor;
    public bool Patient => Role == Policy.Patient;
    public bool Reception => Role == Policy.Reception;
    public void Require(bool condition)
    {
        if (!condition)
            throw new Fault(403, "Permission denied");
    }
}
public sealed class Fault(int status, string message) : Exception(message)
{
    public int Status => status;
    public static Fault Missing() => new(404, "Resource not found");
    public static void Check(bool valid, string message)
    {
        if (!valid)
            throw new Fault(400, message);
    }
}