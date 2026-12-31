-- Reference data only. No credentials, staff or patient records.
INSERT INTO auth.roles(id,name,normalized_name,concurrency_stamp)
SELECT ('00000000-0000-4000-8000-00000000000'||n)::uuid, label, upper(label), gen_random_uuid()::text
FROM (VALUES (1,'Admin'),(2,'Doctor'),(3,'Receptionist'),(4,'Patient')) AS roles(n,label)
ON CONFLICT (normalized_name) DO NOTHING;

INSERT INTO clinic.specializations(id,name)
SELECT ('00000000-0000-4000-8000-00000000001'||n)::uuid, label
FROM (VALUES (1,'Cardiology'),(2,'General Medicine'),(3,'Dermatology'),(4,'Pediatrics'),(5,'Orthopedics')) AS specs(n,label)
ON CONFLICT (lower(btrim(name))) DO NOTHING;
