# ClinicCompanion

**CARS — Clinic Appointment & Record System**

ClinicCompanion helps patients plan a clinic visit and stay connected with their care team. Patients can browse specialties and doctors before signing in, choose an available appointment time, and return after a visit to review notes, prescriptions and shared files.

## From booking to follow-up

- **Patients** can register, book a visit, reschedule or cancel eligible appointments, and access their own records.
- **Receptionists** coordinate appointments, confirm visits and help patients manage their schedules.
- **Doctors** review assigned visits, document care and share supporting files with patients.
- **Administrators** manage accounts, specialties, doctor availability and clinic activity logs.

Each role has a dedicated view. The clinic calendar brings appointments and availability together, while completed visits keep clinical notes and attachments linked to the correct patient.

## Technology

The responsive React and TypeScript website connects to an ASP.NET Core 10 API. PostgreSQL stores clinic data, and ASP.NET Core Identity manages accounts. The API checks roles and record ownership before granting access.

The project includes fictional development data for demonstrations. Deployment and privacy reviews are required before handling real patient information.
