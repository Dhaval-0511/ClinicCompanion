using Clinic.Application;
using Xunit;
public class ScheduleTests
{
    [Fact]
    public void Hours()
    {
        Assert.Throws<Fault>(() => Schedule.Validate(new Window(0, new(12, 0), new(11, 0), 30)));
        Assert.Equal(3, Schedule.Utc(new DateTime(2026, 1, 4, 9, 0, 0)).Hour);
    }
}