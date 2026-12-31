-- Run inside a transaction. Never commit the synthetic fixture.
SAVEPOINT cars_fixture;
DO $$
DECLARE actor uuid; doc uuid; patient uuid; visit uuid;
    t timestamptz := date_trunc('day', now()) + interval '10 days 6 hours';
BEGIN
    IF (SELECT count(*) FROM auth.roles) <> 4 OR (SELECT count(*) FROM clinic.specializations) <> 5
       OR (SELECT count(*) FROM pg_tables WHERE schemaname IN ('auth','clinic','clinical','audit')) <> 19 THEN
        RAISE EXCEPTION 'Unexpected baseline or duplicate seed data';
    END IF;
    IF has_table_privilege('cars_runtime','clinic.appointments','DELETE')
       OR has_table_privilege('cars_runtime','audit.audit_events','UPDATE')
       OR has_table_privilege('cars_runtime','clinical.medical_records','TRUNCATE')
       OR NOT has_table_privilege('cars_runtime','clinic.appointments','INSERT')
       OR has_table_privilege('cars_audit_reader','clinical.prescriptions','SELECT') THEN
        RAISE EXCEPTION 'Incorrect grants';
    END IF;
    INSERT INTO auth.users(full_name,email,user_name,normalized_email,normalized_user_name,phone_number)
    VALUES ('Fixture','fixture@example.invalid','fixture@example.invalid','FIXTURE@EXAMPLE.INVALID','FIXTURE@EXAMPLE.INVALID','+919999999999')
    RETURNING id INTO actor;
    BEGIN
        INSERT INTO auth.users(full_name,email,user_name,normalized_email,normalized_user_name,phone_number)
        SELECT full_name,email,user_name,normalized_email,normalized_user_name,phone_number FROM auth.users WHERE id=actor;
        RAISE EXCEPTION 'Duplicate user allowed';
    EXCEPTION WHEN unique_violation THEN NULL; END;
    INSERT INTO auth.user_roles SELECT actor,id FROM auth.roles WHERE name='Doctor';
    INSERT INTO clinic.doctors(user_id,specialization_id,license_no,fee)
        SELECT actor,id,'TEST',100 FROM clinic.specializations WHERE name='Cardiology' RETURNING id INTO doc;
    INSERT INTO clinic.patients(walk_in_name) VALUES ('Fixture') RETURNING id INTO patient;
    INSERT INTO clinic.work_windows(doctor_id,iso_weekday,opens_at,closes_at,slot_minutes)
        VALUES(doc,1,'09:00','12:00',30);
    BEGIN
        INSERT INTO clinic.work_windows(doctor_id,iso_weekday,opens_at,closes_at,slot_minutes)
            VALUES(doc,1,'11:00','13:00',30);
        RAISE EXCEPTION 'Overlapping windows allowed';
    EXCEPTION WHEN exclusion_violation THEN NULL; END;
    INSERT INTO clinic.appointments(doctor_id,patient_id,starts_at,ends_at,created_by)
        VALUES(doc,patient,t,t+interval '30 min',actor) RETURNING id INTO visit;
    BEGIN
        INSERT INTO clinic.appointments(doctor_id,patient_id,starts_at,ends_at,created_by)
            VALUES(doc,patient,t+interval '15 min',t+interval '45 min',actor);
        RAISE EXCEPTION 'Overlapping visits allowed';
    EXCEPTION WHEN exclusion_violation THEN NULL; END;
    INSERT INTO clinic.appointments(doctor_id,patient_id,starts_at,ends_at,created_by)
        VALUES(doc,patient,t+interval '30 min',t+interval '60 min',actor);
    BEGIN
        UPDATE clinic.appointments SET status='Completed',updated_by=actor WHERE id=visit;
        RAISE EXCEPTION 'Skipped confirmation';
    EXCEPTION WHEN check_violation THEN NULL; END;
    UPDATE clinic.appointments SET status='Cancelled', cancelled_at=now(),cancelled_by=actor,updated_by=actor WHERE id=visit;
    INSERT INTO clinic.appointments(doctor_id,patient_id,starts_at,ends_at,created_by)
        VALUES(doc,patient,t,t+interval '30 min',actor) RETURNING id INTO visit;
    UPDATE clinic.appointments SET status='Confirmed',updated_by=actor WHERE id=visit;
    UPDATE clinic.appointments SET status='Completed',updated_by=actor WHERE id=visit;
    IF (SELECT count(*) FROM clinic.appointment_events WHERE appointment_id=visit) <> 3 THEN
        RAISE EXCEPTION 'Missing events';
    END IF;
    INSERT INTO clinical.medical_records(appointment_id,notes,created_by) VALUES(visit,'Fixture',actor);
    BEGIN
        INSERT INTO clinical.medical_records(appointment_id,notes,created_by) VALUES(visit,'Fixture',actor);
        RAISE EXCEPTION 'Second record allowed';
    EXCEPTION WHEN unique_violation THEN NULL; END;
    INSERT INTO clinical.prescriptions(appointment_id,original_name,content_type,size_bytes,created_by)
        VALUES(visit,'fixture.pdf','application/pdf',5242880,actor);
    BEGIN
        INSERT INTO clinical.prescriptions(appointment_id,original_name,content_type,size_bytes,created_by)
            VALUES(visit,'fixture.pdf','application/pdf',5242881,actor);
        RAISE EXCEPTION 'Oversized file allowed';
    EXCEPTION WHEN check_violation THEN NULL; END;
END $$;
ROLLBACK TO SAVEPOINT cars_fixture;
RELEASE SAVEPOINT cars_fixture;
DO $$
BEGIN
    IF EXISTS (SELECT FROM auth.users) OR EXISTS (SELECT FROM clinic.appointments)
       OR EXISTS (SELECT FROM clinic.patients) THEN RAISE EXCEPTION 'Unexpected fixture data'; END IF;
END $$;
SELECT 'CARS baseline checks passed; fixtures rolled back' AS result;
