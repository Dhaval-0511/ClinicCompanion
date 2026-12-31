using Xunit;
using Clinic.Domain;
public class PolicyTests
{
    [Theory]
    [InlineData(119, false)]
    [InlineData(120, true)]
    public void Cutoff(int minutes, bool allowed) => Assert.Equal(allowed, Policy.CanCancel(DateTimeOffset.UnixEpoch.AddMinutes(minutes), DateTimeOffset.UnixEpoch));
    [Fact] public void Terminal() => Assert.False(Policy.Transition("Completed", "Confirmed"));
}