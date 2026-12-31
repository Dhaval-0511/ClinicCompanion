public class OperationTests : ApiFixture
{
    [Fact]
    public async Task SchemaDocsAndLogs()
    {
        var (client, _) = await As(Policy.Admin);
        await Json(await client.GetAsync("/api/v1/admin/logs"));
        var spec = await Json(await client.GetAsync("/swagger/v1/swagger.json"));
        Assert.True(spec.GetProperty("paths").TryGetProperty("/api/v1/auth/register", out _));
        var first = await Json(await client.GetAsync("/api/v1/specializations"));
        var second = await Json(await client.GetAsync("/api/v1/specializations"));
        Assert.Equal(first.ToString(), second.ToString());
        var (staff, _) = await As(Policy.Reception);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/v1/admin/logs")).StatusCode);
    }
}