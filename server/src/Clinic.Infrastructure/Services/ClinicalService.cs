using Clinic.Application;
namespace Clinic.Infrastructure;

public sealed class ClinicalService(Actor actor, Store db, IFileStorage storage)
{
    const string Scope = """
    join clinic.appointments a on a.id=f.appointment_id
    join clinic.doctors d on d.id=a.doctor_id join clinic.patients p on p.id=a.patient_id
    where not a.is_deleted and not f.is_deleted and
    (@admin or (@doctor and d.user_id=@user) or (@patient and p.user_id=@user))
    """;
    object Access(Guid? id = null, Guid? visit = null, Guid? patientId = null) => new { id, visit, patientId, admin = actor.Admin, doctor = actor.Doctor, patient = actor.Patient, user = actor.Id };
    async Task CanWrite(Guid visit, bool notes, CancellationToken ct)
    {
        actor.Require(notes ? actor.Doctor : !actor.Reception);
        var status = await db.Find<string>("""
     select a.status from clinic.appointments a
     join clinic.doctors d on d.id=a.doctor_id join clinic.patients p on p.id=a.patient_id
     where not a.is_deleted and a.id=@visit and
     (@admin or (@doctor and d.user_id=@user) or (@patient and p.user_id=@user)) for update of a
     """, Access(visit: visit), ct) ?? throw Fault.Missing();
        Fault.Check(status is "Confirmed" or "Completed" || (!notes && status == "Pending"), "Visit does not allow this action");
    }
    public async Task<Guid> Write(Guid visit, RecordInput data, CancellationToken ct)
    {
        Fault.Check(!string.IsNullOrWhiteSpace(data.Notes) || !string.IsNullOrWhiteSpace(data.Diagnosis), "Enter notes or diagnosis");
        await using var tx = await db.Begin(ct);
        await CanWrite(visit, true, ct);
        var id = await db.Find<Guid?>("""
      insert into clinical.medical_records as r(appointment_id,diagnosis,notes,created_by)
      values(@visit,@Diagnosis,@Notes,@by) on conflict(appointment_id) do update
      set diagnosis=excluded.diagnosis,notes=excluded.notes,updated_by=@by where not r.is_deleted returning id
      """, new
        {
            visit,
            data.Diagnosis,
            data.Notes,
            by = actor.Id
        }, ct) ?? throw new Fault(409, "Restore archived record first");
        await db.Audit(actor.Id, "Update", "MedicalRecord", id, ct);
        await tx.CommitAsync(ct);
        return id;
    }
    public async Task<Paged> List(bool files, Guid? visit, Guid? patientId, Page page, CancellationToken ct)
    {
        actor.Require(!actor.Reception && (files || !actor.Admin));
        var query = (files ? """
       select f.id,f.appointment_id as "appointmentId",f.created_at as "uploadedAt",f.original_name as "fileName",f.size_bytes as size,f.content_type as "contentType"
       from clinical.prescriptions f
       """ : """
       select f.id,f.appointment_id as "appointmentId",f.diagnosis,f.notes,f.updated_at as "updatedAt"
       from clinical.medical_records f
       """) + " " + Scope + " and (@visit::uuid is null or a.id=@visit) and (@patientId::uuid is null or p.id=@patientId)" + (files ? " and f.storage_state='Ready'" : "");
        var rows = await db.Read(query, Access(visit: visit, patientId: patientId), page, ct, files ? "uploadedAt" : "updatedAt");
        if (rows.Total > 0)
            await db.Audit(actor.Id, "Read", files ? "Prescription" : "MedicalRecord", visit ?? patientId ?? actor.Id, ct);
        return rows;
    }
    public async Task<Guid> Add(Guid visit, Stream file, string name, string mime, long size, CancellationToken ct)
    {
        actor.Require(!actor.Reception);
        var header = new byte[8];
        var length = await file.ReadAtLeastAsync(header, 8, false, ct);
        FilePolicy.Validate(name, mime, size, header.AsSpan(0, length));
        file.Position = 0;
        var key = Guid.NewGuid();
        await using var tx = await db.Begin(ct);
        await CanWrite(visit, false, ct);
        var id = await db.One<Guid>("""
     insert into clinical.prescriptions(appointment_id,original_name,storage_key,content_type,size_bytes,created_by)
     values(@visit,@name,@key,@mime,@size,@by) returning id
     """, new
        {
            visit,
            name,
            key,
            mime,
            size,
            by = actor.Id
        }, ct);
        try
        {
            await storage.Save(key, file, ct);
            await db.Run("update clinical.prescriptions set storage_state='Ready' where id=@id", new
            {
                id
            }, ct);
            await db.Audit(actor.Id, "Upload", "Prescription", id, ct);
        }
        catch { storage.Discard(key); throw; }
        await tx.CommitAsync(ct);
        return id;
    }
    public async Task<(Stream Stream, string Name, string Mime)> Download(Guid id, CancellationToken ct)
    {
        actor.Require(!actor.Reception);
        var row = await db.Find<Attachment>("select f.storage_key as key,f.original_name as name,f.content_type as mime from clinical.prescriptions f " + Scope + " and f.storage_state='Ready' and f.id=@id", Access(id), ct) ?? throw Fault.Missing();
        await db.Audit(actor.Id, "Download", "Prescription", id, ct);
        return (storage.Open(row.Key), row.Name, row.Mime);
    }
    private sealed record Attachment(Guid Key, string Name, string Mime);
}