public class AuthTests : ApiFixture
{
    const string Root = "/api/v1/auth/";
    [Fact]
    public async Task RotateLogout()
    {
        var c = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(Root + "me")).StatusCode);
        var input = Input();
        var res = await Json(await c.PostAsJsonAsync(Root + "register", input));
        Assert.Equal("Patient", res.GetProperty("user").GetProperty("role").GetString());
        c.DefaultRequestHeaders.Authorization = new("Bearer", res.GetProperty("accessToken").GetString());
        await Json(await c.GetAsync(Root + "me"));
        var next = await Json(await c.PostAsync(Root + "refresh", null));
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(Root + "me")).StatusCode);
        c.DefaultRequestHeaders.Authorization = new("Bearer", next.GetProperty("accessToken").GetString());
        await Json(await c.GetAsync(Root + "me"));
        (await c.PostAsync(Root + "logout", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(Root + "me")).StatusCode);
    }
    [Fact]
    public async Task Reset()
    {
        var c = Client();
        var input = Input();
        var result = await Json(await c.PostAsJsonAsync(Root + "register", input));
        var id = result.GetProperty("user").GetProperty("id").GetGuid();
        using var scope = Services.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<Account>>();
        var token = await manager.GeneratePasswordResetTokenAsync((await manager.FindByIdAsync(id.ToString()))!);
        var data = new Reset(id, token, Password + "1");
        (await c.PostAsJsonAsync(Root + "reset-password", data)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync(Root + "reset-password", data)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsJsonAsync(Root + "login", new Login(input.Email, Password))).StatusCode);
        await Json(await c.PostAsJsonAsync(Root + "login", new Login(input.Email, data.Password)));
    }
    [Fact]
    public async Task RateLimit()
    {
        var c = Client();
        for (int i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Accepted, (await c.PostAsJsonAsync(Root + "forgot-password", new Recovery(Email()))).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await c.PostAsJsonAsync(Root + "forgot-password", new Recovery(Email()))).StatusCode);
    }
}