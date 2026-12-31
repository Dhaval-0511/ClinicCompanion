using Clinic.Infrastructure;
using Clinic.Application;
using Clinic.Domain;
public static class VisitEndpoints
{
    public static void MapVisits(this RouteGroupBuilder api)
    {
        var docs = api.MapGroup("/doctors/{doctor:guid}").WithTags("Availability");
        docs.MapGet("/slots", (Guid doctor, DateOnly date, CalendarService svc, CancellationToken ct) => svc.Slots(doctor, date.ToDateTime(TimeOnly.MinValue), null, ct));
        docs.MapPost("/windows", (Guid doctor, Window window, Actor actor, CalendarService svc, CancellationToken ct) => svc.Add(doctor, window, null, actor, ct));
        docs.MapPost("/time-off", (Guid doctor, Period period, Actor actor, CalendarService svc, CancellationToken ct) => svc.Add(doctor, null, period, actor, ct));
        foreach (var path in new[] { "windows", "time-off" })
        {
            docs.MapGet("/" + path, (Guid doctor, [AsParameters] Page page, CalendarService svc, Actor actor, CancellationToken ct) => svc.Hours(doctor, path == "time-off", page, actor, ct));
            api.MapDelete("/" + path + "/{id:guid}", async (Guid id, Actor actor, ArchiveService svc, CancellationToken ct) =>
            {
                await svc.Change(path, id, false, actor, ct);
                return Results.NoContent();
            });
        }
        var visits = api.MapGroup("/appointments").WithTags("Appointments");
        visits.MapGet("", ([AsParameters] Page page, Guid? doctorId, DateOnly? date, string? status, VisitService svc, CancellationToken ct) => svc.List(page, doctorId, date, status, ct));
        visits.MapGet("/{id:guid}", (Guid id, VisitService svc, CancellationToken ct) => svc.Get(id, ct));
        visits.MapPost("", async (Booking input, VisitService svc, CancellationToken ct) =>
        {
            var id = await svc.Book(input, ct);
            return Results.Created("/api/v1/appointments/" + id, await svc.Get(id, ct));
        });
        visits.MapPut("/{id:guid}/reschedule", async (Guid id, Move data, VisitService svc, CancellationToken ct) =>
        {
            await svc.Change(id, data.Version, data.StartTime, null, ct);
            return await svc.Get(id, ct);
        });
        visits.MapPatch("/{id:guid}/status", async (Guid id, StatusChange data, VisitService svc, CancellationToken ct) =>
        {
            await svc.Change(id, data.Version, null, data.Status, ct);
            return await svc.Get(id, ct);
        });
        visits.MapDelete("/{id:guid}", async (Guid id, long version, VisitService svc, CancellationToken ct) =>
        {
            await svc.Change(id, version, null, "Cancelled", ct);
            return Results.NoContent();
        });
        api.MapDelete("/admin/appointments/{id:guid}", async (Guid id, Actor actor, ArchiveService svc, CancellationToken ct) =>
        {
            await svc.Change("appointments", id, false, actor, ct);
            return Results.NoContent();
        });
    }
}