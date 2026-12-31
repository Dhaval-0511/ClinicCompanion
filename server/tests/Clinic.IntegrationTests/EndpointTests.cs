public class EndpointTests : ApiFixture
{
    [Fact]
    public async Task DocumentedOperations()
    {
        var schema = await Json(await Client().GetAsync("/swagger/v1/swagger.json"));
        var routes = schema.GetProperty("paths").EnumerateObject()
            .SelectMany(p => p.Value.EnumerateObject()
                .Where(o => o.Name is "post" or "get" or "put" or "patch" or "delete")
                .Select(o => $"{o.Name.ToUpperInvariant()} {p.Name.TrimEnd('/')}")).ToArray();
        Assert.NotEmpty(routes);
        if (Environment.GetEnvironmentVariable("CARS_TEST_REPORT") is string directory)
            await File.WriteAllLinesAsync(Path.Combine(directory, "expected.txt"), routes);
    }

    [Fact]
    public async Task DirectoryLifecycle()
    {
        var (c, _) = await As(Policy.Admin);
        const string root = "/api/v1/";
        async Task<Guid> Add(string table, object input) =>
            (await Json(await c.PostAsJsonAsync(root + table, input))).GetProperty("id").GetGuid();
        async Task Delete(string route) =>
            (await c.DeleteAsync(root + route)).EnsureSuccessStatusCode();

        var person = Input();
        var staff = await Add("users", new NewAccount(person.FullName, person.Email, person.Phone,
            Password, Policy.Reception, null, null));
        var account = "users/" + staff;
        await Json(await c.PutAsJsonAsync(root + account, new UserEdit("Updated receptionist", person.Phone)));
        Assert.Equal("Updated receptionist", (await Json(await c.GetAsync(root + account))).GetProperty("name").GetString());
        await Delete(account);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync(root + account)).StatusCode);

        var patient = await Add("patients", new { walkInName = "Walk-in" });
        var profile = "patients/" + patient;
        var uniqueName = "Updated-" + patient;
        await Json(await c.PutAsJsonAsync(root + profile, new { walkInName = uniqueName, dateOfBirth = "1995-01-02", bloodGroup = "O+" }));
        Assert.Contains("1995-01-02", (await Json(await c.GetAsync(root + profile))).ToString());
        Assert.Contains(patient.ToString(), (await Json(await c.GetAsync(root + "patients?search=" + uniqueName))).ToString());
        await Delete(profile);

        var specialty = await Add("specializations", new { name = Guid.NewGuid().ToString() });
        var category = "specializations/" + specialty;
        var name = "Specialty " + Guid.NewGuid();
        await Json(await c.PutAsJsonAsync(root + category, new { name }));
        Assert.Equal(name, (await Json(await c.GetAsync(root + category))).GetProperty("name").GetString());

        var d = Input();
        var doctor = await Add("doctors", new NewAccount(d.FullName, d.Email, d.Phone, Password,
            Policy.Doctor, specialty, Guid.NewGuid().ToString(), 200));
        var route = "doctors/" + doctor;
        await Json(await c.PutAsJsonAsync(root + route, new DoctorEdit(specialty, Guid.NewGuid().ToString(), 350)));
        Assert.Equal(350m, (await Json(await c.GetAsync(root + route))).GetProperty("fee").GetDecimal());
        await Delete(route);
        await Delete(category);
    }
}