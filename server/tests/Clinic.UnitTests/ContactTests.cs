using Clinic.Application;
using Xunit;
public class ContactTests
{
    [Fact]
    public void Phone()
    {
        Assert.Equal("+919876543210", Contact.Phone("9876543210"));
        Assert.Throws<Fault>(() => Contact.Phone("123"));
    }
    [Fact]
    public void Email()
    {
        Assert.Throws<Fault>(() => Contact.Email(null));
    }
}