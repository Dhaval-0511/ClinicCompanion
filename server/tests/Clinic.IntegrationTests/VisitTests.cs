public class VisitTests : ApiFixture
{
    protected const string Root = "/api/v1/appointments";
    protected async Task<(HttpClient admin, HttpClient doctor, HttpClient patient, Guid id, DateTimeOffset start)> Arrange()
    {
        var (admin, _) = await As(Policy.Admin);
        var input = Input();
        var doc = await Json(await admin.PostAsJsonAsync("/api/v1/doctors", new NewAccount(input.FullName, input.Email, input.Phone, Password, "Doctor", Guid.Parse("00000000-0000-4000-8000-000000000011"), Guid.NewGuid().ToString())));
        var id = doc.GetProperty("id").GetGuid();
        var doctor = Client();
        var login = await Json(await doctor.PostAsJsonAsync("/api/v1/auth/login", new Login(input.Email, Password)));
        doctor.DefaultRequestHeaders.Authorization = new("Bearer", login.GetProperty("accessToken").GetString());
        var patient = Client();
        var auth = await Json(await patient.PostAsJsonAsync("/api/v1/auth/register", Input()));
        patient.DefaultRequestHeaders.Authorization = new("Bearer", auth.GetProperty("accessToken").GetString());
        var day = DateTime.UtcNow.Date.AddDays(4);
        var path = "/api/v1/doctors/" + id;
        await Json(await admin.PostAsJsonAsync(path + "/windows", new Window(day.DayOfWeek == 0 ? 7 : (int)day.DayOfWeek, new(9, 0), new(12, 0), 30)));
        var slots = await Json(await patient.GetAsync(path + "/slots?date=" + day.ToString("yyyy-MM-dd")));
        Assert.Equal(6, slots.GetArrayLength());
        return (admin, doctor, patient, id, slots[0].GetProperty("startTime").GetDateTimeOffset());
    }
    [Fact]
    public async Task Clinical()
    {
        var (admin, doctor, patient, id, start) = await Arrange();
        var response = await Json(await patient.PostAsJsonAsync(Root, new Booking(id, null, start, null)));
        var visit = response.GetProperty("id").GetGuid();
        var path = Root + "/" + visit;
        var details = await Json(await patient.GetAsync(path));
        Assert.Equal(visit, details.GetProperty("id").GetGuid());
        Assert.Equal("Pending", details.GetProperty("status").GetString());
        await Json(await doctor.PatchAsJsonAsync(path + "/status", new StatusChange("Confirmed", response.GetProperty("version").GetInt64())));
        await Json(await doctor.PutAsJsonAsync(path + "/record", new RecordInput("Fixture", "Private")));
        var own = await Json(await patient.GetAsync("/api/v1/records"));
        Assert.Contains("Private", own.ToString());
        var patientId = response.GetProperty("patientId").GetGuid();
        var recordId = own.GetProperty("items")[0].GetProperty("id").GetGuid();
        await Json(await patient.GetAsync($"/api/v1/patients/{patientId}/records"));
        (await admin.DeleteAsync("/api/v1/records/" + recordId)).EnsureSuccessStatusCode();
        Assert.Equal(0, (await Json(await patient.GetAsync("/api/v1/records"))).GetProperty("total").GetInt32());
        (await admin.PostAsync("/api/v1/admin/restore/records/" + recordId, null)).EnsureSuccessStatusCode();
        var (reception, _) = await As(Policy.Reception);
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync("/api/v1/records")).StatusCode);
        var (other, _) = await As(Policy.Doctor);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
        const string files = "/api/v1/prescriptions";
        Task<HttpResponseMessage> Upload(string body)
        {
            var form = new MultipartFormDataContent();
            form.Add(new StringContent(visit.ToString()), "appointmentId");
            var file = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(body));
            file.Headers.ContentType = new("application/pdf");
            form.Add(file, "file", "test.pdf");
            return doctor.PostAsync(files, form);
        }
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await Upload("invalid")).StatusCode);
        var fileId = (await Json(await Upload("%PDF-fixture"))).GetProperty("id").GetGuid();
        Assert.Contains(fileId.ToString(), (await Json(await patient.GetAsync(files))).ToString());
        var download = files + "/" + fileId + "/download";
        Assert.Equal("%PDF-fixture", await patient.GetStringAsync(download));
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(download)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync(download)).StatusCode);
        (await admin.DeleteAsync(files + "/" + fileId)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await patient.GetAsync(download)).StatusCode);
        (await admin.PostAsync("/api/v1/admin/restore/prescriptions/" + fileId, null)).EnsureSuccessStatusCode();
        Assert.Equal("%PDF-fixture", await patient.GetStringAsync(download));
    }
    [Fact]
    public async Task BookingRace()
    {
        var (admin, doctor, patient, id, start) = await Arrange();
        var input = new Booking(id, null, start, "test");
        var requests = await Task.WhenAll(patient.PostAsJsonAsync(Root, input), patient.PostAsJsonAsync(Root, input));
        var booked = await Json(requests.FirstOrDefault(x => x.IsSuccessStatusCode) ?? requests[0]);
        Assert.Single(requests, x => x.StatusCode == HttpStatusCode.Conflict);
        var path = Root + "/" + booked.GetProperty("id").GetGuid();
        var version = booked.GetProperty("version").GetInt64();
        Assert.Equal(HttpStatusCode.Forbidden, (await patient.PatchAsJsonAsync(path + "/status", new StatusChange("Confirmed", version))).StatusCode);
        var confirmed = await Json(await doctor.PatchAsJsonAsync(path + "/status", new StatusChange("Confirmed", version)));
        Assert.Equal(HttpStatusCode.Conflict, (await patient.DeleteAsync(path + "?version=" + version)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/v1/doctors/" + id + "/time-off", new Period(start, start.AddHours(1)))).StatusCode);
        var moved = await Json(await patient.PutAsJsonAsync(path + "/reschedule", new Move(start.AddMinutes(30), confirmed.GetProperty("version").GetInt64())));
        (await patient.DeleteAsync(path + "?version=" + moved.GetProperty("version"))).EnsureSuccessStatusCode();
        var list = await Json(await patient.GetAsync(Root));
        Assert.Equal("Cancelled", list.GetProperty("items")[0].GetProperty("status").GetString());
        (await admin.DeleteAsync("/api/v1/admin/appointments/" + booked.GetProperty("id").GetGuid())).EnsureSuccessStatusCode();
        await Json(await patient.PostAsJsonAsync(Root, input with
        {
            StartTime = start.AddMinutes(30)
        }));
    }
}