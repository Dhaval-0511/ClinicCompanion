# Clinic.Application

Planned responsibilities. These files will be implemented during backend development.

| Folder | Planned files and responsibility |
|---|---|
| `Abstractions/` | IClinicDbContext.cs, ICurrentUser.cs, IFileStorage.cs, IEmailSender.cs and IIdentityService.cs describe the services that use cases need. |
| `Common/` | Result.cs and PagedResult.cs represent operation results and paginated lists. |
| `Features/Auth/` | AuthService.cs coordinates registration, sign-in, refresh, sign-out, forgot password and reset password. Keep request models and validators alongside it. |
| `Features/Appointments/` | AppointmentService.cs checks permissions, hours, slot availability, cancellations and status transitions. |
| `Features/Doctors/` | DoctorService.cs manages doctor profiles and availability. |
| `Features/Patients/` | PatientService.cs handles patient profiles and permitted lookups. |
| `Features/Specializations/` | SpecializationService.cs manages the specialty directory. |
| `Features/Prescriptions/` | PrescriptionService.cs validates access and coordinates authorized upload and download. |
| `Features/MedicalRecords/` | MedicalRecordService.cs checks treatment relationships and manages notes. |
| `Features/Admin/` | AdminService.cs coordinates account administration, restoration and audit views. |
| `Mapping/` | MappingProfile.cs maps domain objects to response models. Return only permitted fields. |
