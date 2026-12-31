using Microsoft.EntityFrameworkCore.Migrations;

namespace Clinic.Infrastructure.Persistence.Migrations;

/// <summary>Adopt the pre-existing SQL schema without re-creating or deleting clinic data.</summary>
public partial class CarsBaseline : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $check$
            DECLARE required_table text;
            BEGIN
              FOREACH required_table IN ARRAY ARRAY[
                'auth.users','auth.roles','auth.user_roles','auth.user_claims','auth.role_claims',
                'auth.user_logins','auth.user_tokens','auth.user_passkeys','auth.refresh_tokens',
                'clinic.patients','clinic.doctors','clinic.specializations','clinic.appointments',
                'clinic.work_windows','clinic.time_off','clinic.appointment_events',
                'clinical.prescriptions','clinical.medical_records','audit.audit_events'
              ] LOOP
                IF to_regclass(required_table) IS NULL THEN
                    RAISE EXCEPTION 'Missing %. Install the reviewed SQL baseline first.', required_table;
                END IF;
              END LOOP;
              IF NOT EXISTS (SELECT FROM pg_constraint WHERE conrelid='clinic.appointments'::regclass
                  AND conname='no_doctor_overlap' AND contype='x')
                 OR NOT EXISTS (SELECT FROM pg_trigger WHERE tgrelid='clinic.appointments'::regclass
                  AND tgname='capture_visit' AND tgenabled='O') THEN
                RAISE EXCEPTION 'Missing appointment protection';
              END IF;
              PERFORM id,normalized_email,is_deleted,security_stamp,phone_number,deleted_at,deleted_by FROM auth.users LIMIT 0;
              PERFORM token_hash,family_id,revoked_at,replaced_by_id FROM auth.refresh_tokens LIMIT 0;
              PERFORM id,starts_at,ends_at,status,xmin FROM clinic.appointments LIMIT 0;
            END $check$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Only remove the EF history marker. The original SQL schema predates EF Core.
    }
}