public class DirectoryTests : ApiFixture
{
    [Fact]
    public async Task Directories()
    {
        var (admin, _) = await As(Policy.Admin);
        var name = Guid.NewGuid().ToString();
        var specialty = await Json(await admin.PostAsJsonAsync("/api/v1/specializations", new
        {
            name
        }));
        var id = specialty.GetProperty("id").GetGuid();
        var input = Input();
        var doctor = await Json(await admin.PostAsJsonAsync("/api/v1/doctors", new NewAccount(input.FullName, input.Email, input.Phone, input.Password, "Doctor", id, name, 120)));
        var doc = doctor.GetProperty("id").GetGuid();
        var docs = await Json(await Client().GetAsync("/api/v1/doctors?specialization=" + id));
        Assert.Equal(1, docs.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync("/api/v1/specializations/" + id)).StatusCode);
        (await admin.DeleteAsync("/api/v1/doctors/" + doc)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/v1/doctors/" + doc)).StatusCode);
        (await admin.PostAsync("/api/v1/admin/restore/doctors/" + doc, null)).EnsureSuccessStatusCode();
        await Json(await admin.GetAsync("/api/v1/doctors/" + doc));
        var patient = await Json(await admin.PostAsJsonAsync("/api/v1/patients", new
        {
            walkInName = "Guest",
            allergies = "Private"
        }));
        var (staff, _) = await As(Policy.Reception);
        var view = await Json(await staff.GetAsync("/api/v1/patients/" + patient.GetProperty("id").GetGuid()));
        Assert.DoesNotContain("Private", view.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.DeleteAsync("/api/v1/doctors/" + doc)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/v1/users?pageSize=51")).StatusCode);
        await Json(await admin.GetAsync("/api/v1/admin/deleted"));
    }
}