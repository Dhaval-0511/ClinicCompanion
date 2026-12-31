using Clinic.Application;
using Clinic.Infrastructure;
using Clinic.Domain;
public static class DirectoryEndpoints
{
    public static void MapDirectory(this RouteGroupBuilder api)
    {
        foreach (var kind in new[] { "doctors", "patients", "users", "specializations" })
        {
            var group = api.MapGroup("/" + kind).WithTags(kind);
            var list = group.MapGet("", (DirectoryService svc, Microsoft.Extensions.Caching.Distributed.IDistributedCache cache, [AsParameters] Page page, string? specialization, CancellationToken ct) => Operations.Directory(kind, svc, cache, page, specialization, ct));
            var detail = group.MapGet("/{id:guid}", (Guid id, HttpContext ctx, DirectoryService svc, CancellationToken ct) => svc.Detail(kind, id, ctx.User.Identity?.IsAuthenticated == true ? ctx.RequestServices.GetRequiredService<Actor>() : null, ct));
            if (kind == "patients")
                list.RequireAuthorization(p => p.RequireRole(Policy.Admin, Policy.Reception));
            else if (kind == "users")
            {
                list.RequireAuthorization(p => p.RequireRole(Policy.Admin));
                detail.RequireAuthorization(p => p.RequireRole(Policy.Admin));
            }
            else
            {
                list.AllowAnonymous();
                detail.AllowAnonymous();
            }
            group.MapDelete("/{id:guid}", async (Guid id, Actor actor, ArchiveService svc, CancellationToken ct) =>
            {
                await svc.Change(kind, id, false, actor, ct);
                return Results.NoContent();
            });
        }
        api.MapPost("/users", async (NewAccount data, Actor actor, DirectoryService svc, CancellationToken ct) =>
        {
            var id = await svc.Create(data, actor, ct);
            return Created(data.Role switch
            {
                Policy.Patient => "patients",
                Policy.Doctor => "doctors",
                _ => "users"
            }, id);
        });
        api.MapPost("/doctors", async (NewAccount data, Actor actor, DirectoryService svc, CancellationToken ct) => Created("doctors", await svc.Create(data with { Role = Policy.Doctor }, actor, ct)));
        api.MapPost("/patients", async (PatientEdit data, Actor actor, DirectoryService svc, CancellationToken ct) => Created("patients", await svc.Change(actor, null, data, ct)));
        api.MapPost("/specializations", async (SpecialtyEdit data, Actor actor, DirectoryService svc, CancellationToken ct) => Created("specializations", await svc.Change(actor, null, data, ct)));
        api.MapPut("/specializations/{id:guid}", (Guid id, SpecialtyEdit input, Actor actor, DirectoryService svc, CancellationToken ct) => svc.Change(actor, id, input, ct));
        api.MapPut("/doctors/{id:guid}", (Guid id, DoctorEdit input, Actor actor, DirectoryService svc, CancellationToken ct) => svc.Change(actor, id, input, ct));
        api.MapPut("/patients/{id:guid}", (Guid id, PatientEdit input, Actor actor, DirectoryService svc, CancellationToken ct) => svc.Change(actor, id, input, ct));
        api.MapPut("/users/{id:guid}", (Guid id, UserEdit input, Actor actor, DirectoryService svc, CancellationToken ct) => svc.Change(actor, id, input, ct));
        var admin = api.MapGroup("/admin").RequireAuthorization(p => p.RequireRole(Policy.Admin));
        admin.MapGet("/deleted", ([AsParameters] Page page, ArchiveService svc, CancellationToken ct) => svc.Deleted(page, ct));
        admin.MapPost("/restore/{entity}/{id:guid}", async (string entity, Guid id, Actor actor, ArchiveService svc, CancellationToken ct) =>
        {
            await svc.Change(entity, id, true, actor, ct);
            return Results.NoContent();
        });
    }
    static IResult Created(string path, Guid id) => Results.Created($"/api/v1/{path}/{id}", new { id });
}