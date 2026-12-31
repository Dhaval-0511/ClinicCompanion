public class AdditionalTests : ApiFixture
{
    [Fact]
    public async Task DoctorSchedule()
    {
        var (admin, _) = await As(Policy.Admin);
        var data = Input();
        var doc = await Json(await admin.PostAsJsonAsync("/api/v1/doctors", new NewAccount(data.FullName, data.Email, data.Phone, Password, Policy.Doctor, Guid.Parse("00000000-0000-4000-8000-000000000011"), Email(), 500)));
        var id = doc.GetProperty("id").GetGuid();
        var path = "/api/v1/doctors/" + id;
        var info = await Json(await admin.GetAsync(path));
        Assert.True(info.TryGetProperty("licenseNo", out _));
        var pub = await Json(await Client().GetAsync(path));
        Assert.False(pub.TryGetProperty("licenseNo", out _));
        var window = await Json(await admin.PostAsJsonAsync(path + "/windows", new Window(1, new(9, 0), new(10, 0), 30)));
        await Json(await admin.GetAsync(path + "/windows"));
        var leave = await Json(await admin.PostAsJsonAsync(path + "/time-off", new Period(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1))));
        await Json(await admin.GetAsync(path + "/time-off"));
        (await admin.DeleteAsync("/api/v1/time-off/" + leave.GetGuid())).EnsureSuccessStatusCode();
        (await admin.DeleteAsync("/api/v1/windows/" + window.GetGuid())).EnsureSuccessStatusCode();
        await Json(await admin.GetAsync("/api/v1/users"));
    }
    [Fact]
    public async Task InvalidAnonymous()
    {
        var anon = Client();
        foreach (var p in new[] { "appointments", "patients", "prescriptions", "records", "users", "admin/logs", "admin/deleted" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/" + p)).StatusCode);
        }
    }
}