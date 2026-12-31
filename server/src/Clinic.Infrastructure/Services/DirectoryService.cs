using Clinic.Application;
using Clinic.Domain;
namespace Clinic.Infrastructure;

public sealed class DirectoryService(Store db, Accounts accounts)
{
    public const string Doctors = """
    select d.id,u.full_name as name,d.specialization_id as "specializationId",s.name as specialty,d.fee
    from clinic.doctors d join auth.users u on d.user_id=u.id join clinic.specializations s on s.id=d.specialization_id
    where not d.is_deleted and not u.is_deleted and not s.is_deleted
    """;
    const string Users = """
    select u.id,u.full_name as name,u.email,u.phone_number as phone,r.name as role from auth.users u
    join auth.user_roles ur on ur.user_id=u.id join auth.roles r on r.id=ur.role_id where not u.is_deleted
    """;
    const string Patients = """
    select p.id,coalesce(u.full_name,p.walk_in_name) as name,coalesce(u.phone_number,p.walk_in_phone) as phone
    from clinic.patients p left join auth.users u on p.user_id=u.id
    where not p.is_deleted and (u.id is null or not u.is_deleted)
    """;
    public Task<Paged> List(string kind, Page page, string? specialization, CancellationToken ct)
    {
        var sql = kind switch
        {
            "doctors" => Doctors + " and u.full_name ilike @q and (@specialization::text is null or s.name=@specialization or s.id::text=@specialization)",
            "specializations" => "select id,name from clinic.specializations where not is_deleted and name ilike @q",
            "patients" => Patients + " and coalesce(u.full_name,p.walk_in_name) ilike @q",
            "users" => Users + " and u.full_name ilike @q",
            _ => throw Fault.Missing()
        };
        return db.Read(sql, new
        {
            specialization
        }, page, ct, "name", kind == "doctors" ? ["name", "fee", "specialty"] : ["name"]);
    }
    public async Task<object> Detail(string kind, Guid id, Actor? actor, CancellationToken ct)
    {
        var sql = kind switch
        {
            "doctors" => Doctors.Replace("d.fee", actor?.Admin == true ? "d.fee,d.license_no as \"licenseNo\",d.user_id as \"userId\"" : "d.fee") + " and d.id=@id",
            "specializations" => "select id,name from clinic.specializations where not is_deleted and id=@id",
            "users" => Users + " and u.id=@id",
            "patients" when actor?.Reception == true => Patients + " and p.id=@id",
            "patients" => Patients.Replace(" as phone", " as phone,p.date_of_birth::text as dob,p.gender,p.blood_group as \"bloodGroup\",p.allergies,p.emergency_contact_name as \"emergencyContactName\",p.emergency_contact_phone as \"emergencyContactPhone\"") + " and p.id=@id and (@admin or p.user_id=@uid or (@doctor and exists(select 1 from clinic.appointments a join clinic.doctors d on d.id=a.doctor_id where a.patient_id=p.id and d.user_id=@uid and not a.is_deleted and a.status in ('Confirmed','Completed'))))",
            _ => throw Fault.Missing()
        };
        return await db.Find<dynamic>(sql, new
        {
            id,
            admin = actor?.Admin ?? false,
            doctor = actor?.Doctor ?? false,
            uid = actor?.Id
        }, ct) ?? throw Fault.Missing();
    }
    public async Task<Guid> Create(NewAccount data, Actor actor, CancellationToken ct)
    {
        actor.Require(actor.Admin);
        Fault.Check(data.Role is Policy.Doctor or Policy.Admin or Policy.Patient or Policy.Reception, "Unknown role");
        await using var tx = await db.Begin(ct);
        var user = await accounts.Create(data.Credentials, data.Role, ct);
        var id = user.Id;
        if (data.Role == Policy.Doctor)
        {
            id = await db.Find<Guid?>("""
       insert into clinic.doctors(user_id,specialization_id,license_no,fee,created_by)
       select @uid,id,@license,@fee,@by from clinic.specializations where id=@spec and not is_deleted for share returning id
       """, new
            {
                uid = user.Id,
                spec = data.SpecializationId,
                license = Contact.Required(data.LicenseNo),
                data.Fee,
                by = actor.Id
            }, ct) ?? throw Fault.Missing();
        }
        if (data.Role == Policy.Patient)
            id = await db.One<Guid>("insert into clinic.patients(user_id,created_by) values(@uid,@by) returning id", new
            {
                uid = user.Id,
                by = actor.Id
            }, ct);
        await db.Audit(actor.Id, "AssignRole", "User", user.Id, ct);
        await tx.CommitAsync(ct);
        return id;
    }
    public async Task<Guid> Change(Actor actor, Guid? id, object data, CancellationToken ct)
    {
        actor.Require(actor.Admin);
        await using var tx = await db.Begin(ct);
        var by = actor.Id;
        var type = data switch
        {
            DoctorEdit => "Doctor",
            PatientEdit => "Patient",
            UserEdit => "User",
            SpecialtyEdit => "Specialization",
            _ => throw Fault.Missing()
        };
        var result = data switch
        {
            SpecialtyEdit s => await db.Find<Guid?>(id == null ? "insert into clinic.specializations(name,created_by) values(@name,@by) returning id" : "update clinic.specializations set name=@name,updated_by=@by where id=@id and not is_deleted returning id", new { id, name = Contact.Required(s.Name), by }, ct),
            UserEdit u => await db.Find<Guid?>("update auth.users set full_name=@name,phone_number=@phone,phone_number_confirmed=false,updated_by=@by,concurrency_stamp=gen_random_uuid()::text where id=@id and not is_deleted returning id", new { id, name = Contact.Required(u.FullName), phone = Contact.Phone(u.Phone), by }, ct),
            DoctorEdit d => await db.Find<Guid?>("update clinic.doctors set specialization_id=@SpecializationId,license_no=@license,fee=@fee,updated_by=@by where id=@id and not is_deleted and exists(select 1 from clinic.specializations where id=@SpecializationId and not is_deleted) returning id", new { id, d.SpecializationId, license = Contact.Required(d.LicenseNo), d.Fee, by }, ct),
            PatientEdit p => await Patient(id, p, by, ct),
            _ => null
        } ?? throw Fault.Missing();
        await db.Audit(by, id == null ? "Create" : "Update", type, result, ct);
        await tx.CommitAsync(ct);
        return result;
    }
    async Task<Guid?> Patient(Guid? id, PatientEdit p, Guid by, CancellationToken ct)
    {
        Fault.Check(p.DateOfBirth is null || p.DateOfBirth <= DateOnly.FromDateTime(DateTime.UtcNow), "Invalid birth date");
        id ??= await db.One<Guid>("insert into clinic.patients(walk_in_name,created_by) values(@name,@by) returning id", new
        {
            name = Contact.Required(p.WalkInName),
            by
        }, ct);
        return await db.Find<Guid?>("""
      update clinic.patients set walk_in_name=case when user_id is null then coalesce(@name,walk_in_name) end,
      walk_in_phone=case when user_id is null then @phone end,date_of_birth=@birth::date,gender=@Gender,blood_group=@BloodGroup,
      allergies=@Allergies, emergency_contact_name=@EmergencyContactName,emergency_contact_phone=@emergency, updated_by=@by
      where id=@id and not is_deleted returning id
      """, new
        {
            id,
            name = p.WalkInName?.Trim(),
            phone = p.WalkInPhone == null ? null : Contact.Phone(p.WalkInPhone),
            birth = p.DateOfBirth?.ToString("yyyy-MM-dd"),
            p.Gender,
            p.BloodGroup,
            p.Allergies,
            p.EmergencyContactName,
            emergency = p.EmergencyContactPhone == null ? null : Contact.Phone(p.EmergencyContactPhone),
            by
        }, ct);
    }
}