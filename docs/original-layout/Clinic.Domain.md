# Clinic.Domain

Planned responsibilities. These files will be implemented during backend development.

| Folder | Planned files and responsibility |
|---|---|
| `Common/` | BaseEntity.cs holds identity, audit and soft-deletion fields. |
| `Entities/` | Doctor.cs, Patient.cs, Specialization.cs, Appointment.cs, MedicalRecord.cs and Prescription.cs model clinic relationships and business rules. |
| `Enums/` | AppointmentStatus.cs and Role.cs define the allowed status and role names. |
| `Exceptions/` | DomainException.cs represents a broken business rule without HTTP details. |
