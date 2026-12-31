using System.Text;
using System.Net.Mail;
public class RecoveryTests : ApiFixture
{
    [Fact]
    public async Task DispatchAndReplay()
    {
        var c = Client();
        var data = Input();
        var signup = await c.PostAsJsonAsync("/api/v1/auth/register", data);
        await Json(signup);
        var cookie = signup.Headers.GetValues("Set-Cookie").First().Split(';')[0];
        var next = await Json(await c.PostAsync("/api/v1/auth/refresh", null));
        using var duplicate = CreateClient(new()
        {
            HandleCookies = false
        });
        duplicate.DefaultRequestHeaders.Add("X-CARS", "1");
        duplicate.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await duplicate.PostAsync("/api/v1/auth/refresh", null)).StatusCode);
        c.DefaultRequestHeaders.Authorization = new("Bearer", next.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/v1/auth/me")).StatusCode);
        var result = await c.PostAsJsonAsync("/api/v1/auth/forgot-password", new Recovery(data.Email));
        Assert.Equal(HttpStatusCode.Accepted, result.StatusCode);
        var pickup = Environment.GetEnvironmentVariable("Mail__Pickup")!;
        Assert.Contains(Directory.EnumerateFiles(pickup, "*.eml"), path => File.ReadAllText(path).Contains(data.Email));
    }
}