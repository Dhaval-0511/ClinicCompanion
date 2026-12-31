using Xunit;
using Clinic.Application;
using Clinic.Domain;
public class ApplicationTests
{
    [Fact]
    public void AllowedRoles()
    {
        var admin = new Actor(Guid.NewGuid(), Policy.Admin);
        Assert.True(admin.Admin);
        Assert.False(admin.Doctor);
        Assert.False(admin.Patient);
        Assert.False(admin.Reception);
        Assert.Equal(403, Assert.Throws<Fault>(() => admin.Require(false)).Status);
        Assert.Equal(404, Fault.Missing().Status);
    }
    [Fact]
    public void Inputs()
    {
        var data = new NewAccount("Name", "a@example.test", "+919999999999", "Test1234!", "Admin", null, null);
        Assert.Equal(data.Email, Contact.Email(data.Credentials.Email));
        Assert.Equal(data.Phone, Contact.Phone(data.Phone));
        Assert.Equal("ok", Contact.Required(" ok "));
        var page = new Page(2, 10);
        Assert.Equal(10, page.Offset);
        Assert.Throws<Fault>(() => new Page(1, 51).Offset);
        var shift = new Window(1, new(10, 0), new(11, 0), 30);
        Schedule.Validate(shift);
        var date = Schedule.Day(DateTimeOffset.UnixEpoch);
        Assert.Equal(1, date.Day);
    }
}