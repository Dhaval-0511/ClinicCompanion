using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
namespace Clinic.Application;

public sealed record Signup(string FullName, string Email, string Password, string Phone);
public sealed record Login(string Email, string Password);
public sealed record Recovery(string Email);
public sealed record Reset(Guid UserId, string Token, string Password);
public sealed record Profile(Guid Id, string Name, string Email, string Role);
public static class Contact
{
    public static string Phone(string? raw)
    {
        var value = raw?.Trim() ?? "";
        if (Regex.IsMatch(value, "^[6-9][0-9]{9}$"))
            return "+91" + value;
        Fault.Check(Regex.IsMatch(value, @"^\+[1-9][0-9]{7,14}$"), "Invalid phone number");
        return value;
    }
    public static string Email(string? raw)
    {
        var value = raw?.Trim() ?? "";
        Fault.Check(value.Length <= 256 && new EmailAddressAttribute().IsValid(value), "Invalid email address");
        return value;
    }
    public static string Required(string? input, int max = 120)
    {
        var value = input?.Trim() ?? "";
        Fault.Check(value.Length > 0 && value.Length <= max, "Required value missing or too long");
        return value;
    }
}