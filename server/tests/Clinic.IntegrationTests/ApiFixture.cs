global using Clinic.Application;
global using Clinic.Domain;
global using System.Net.Http.Headers;
global using Microsoft.AspNetCore.Identity;
public class ApiFixture : WebApplicationFactory<Program>
{
    public const string Password = "Synthetic.Test8!";
    public ApiFixture()
    {
        var cs = Environment.GetEnvironmentVariable("ConnectionStrings__Default");
        if (cs == null || !cs.StartsWith("Host=127.0.0.1;Port=55489;Database=postgres;Username=cars_dev;"))
            throw new InvalidOperationException("Run server/dev.ps1 test only");
    }
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        if (Environment.GetEnvironmentVariable("CARS_TEST_REPORT") is string dir)
            builder.ConfigureServices(s => s.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter>(new RouteRecorder(dir)));
    }
    public HttpClient Client()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-CARS", "1");
        return client;
    }
    public static string Email() => Guid.NewGuid() + "@example.invalid";
    public static Signup Input() => new("Test User", Email(), Password, "9876543210");
    public static async Task<JsonElement> Json(HttpResponseMessage result)
    {
        var raw = await result.Content.ReadAsStringAsync();
        Assert.True(result.IsSuccessStatusCode, $"{result.StatusCode} {raw}");
        return JsonDocument.Parse(raw).RootElement;
    }
    public async Task<(HttpClient Client, Account User)> As(string role)
    {
        using var scope = Services.CreateScope();
        var data = Input();
        var acct = await scope.ServiceProvider.GetRequiredService<Accounts>().Create(data, role, default);
        var c = Client();
        var login = await Json(await c.PostAsJsonAsync("/api/v1/auth/login", new Login(data.Email, Password)));
        c.DefaultRequestHeaders.Authorization = new("Bearer", login.GetProperty("accessToken").GetString());
        return (c, acct);
    }
}