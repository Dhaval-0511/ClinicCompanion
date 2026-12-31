using Clinic.Application;
using Clinic.Infrastructure;
using FromFormAttribute = Microsoft.AspNetCore.Mvc.FromFormAttribute;
using RequestSizeLimitAttribute = Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute;
public static class ClinicalEndpoints
{
    public static void MapClinical(this RouteGroupBuilder api)
    {
        api.MapPut("/appointments/{id:guid}/record", (Guid id, RecordInput input, ClinicalService svc, CancellationToken ct) => svc.Write(id, input, ct));
        api.MapGet("/patients/{id:guid}/records", (Guid id, [AsParameters] Page page, ClinicalService svc, CancellationToken ct) => svc.List(false, null, id, page, ct));
        foreach (var path in new[] { "records", "prescriptions" })
        {
            api.MapGet("/" + path, (Guid? appointmentId, [AsParameters] Page page, ClinicalService svc, CancellationToken ct) => svc.List(path == "prescriptions", appointmentId, null, page, ct));
            api.MapDelete("/" + path + "/{id:guid}", async (Guid id, Actor actor, ArchiveService svc, CancellationToken ct) =>
            {
                await svc.Change(path, id, false, actor, ct);
                return Results.NoContent();
            });
        }
        api.MapPost("/prescriptions", async ([FromForm] Guid appointmentId, IFormFile file, ClinicalService svc, CancellationToken ct) =>
        {
            await using var stream = file.OpenReadStream();
            var id = await svc.Add(appointmentId, stream, file.FileName, file.ContentType, file.Length, ct);
            return Results.Created($"/api/v1/prescriptions/{id}/download", new
            {
                id
            });
        }).DisableAntiforgery().RequireRateLimiting("upload").WithMetadata(new RequestSizeLimitAttribute(FilePolicy.Limit + 65536));
        api.MapGet("/prescriptions/{id:guid}/download", async (Guid id, ClinicalService svc, CancellationToken ct) =>
        {
            var result = await svc.Download(id, ct);
            return Results.File(result.Stream, result.Mime, result.Name);
        });
    }
}