using Xunit;
using Clinic.Application;
public class FileTests
{
    [Fact]
    public void Limits()
    {
        FilePolicy.Validate("x.pdf", "application/pdf", 5242880, "%PDF-"u8);
        Assert.Throws<Fault>(() => FilePolicy.Validate("x.pdf", "application/pdf", 5242881, "%PDF-"u8));
        Assert.Throws<Fault>(() => FilePolicy.Validate("x.jpg", "image/jpeg", 7, "%PDF-"u8));
    }
}