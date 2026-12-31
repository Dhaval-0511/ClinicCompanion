# DESIGN

See the [proposed PostgreSQL 18 blueprint](../server/docs/Database.md) and [acceptance plan](../server/docs/DatabaseChecks.md) for the detailed database design. Differences from this initial outline are pending review.

## 1. Database Design (ERD)
```
ApplicationUser 1─1 Doctor      Specialization 1─* Doctor
ApplicationUser 1─1 Patient
Doctor 1─* Appointment *─1 Patient
Appointment 1─* Prescription
Appointment 1─1 MedicalRecord
ApplicationUser 1─* RefreshToken
```
### Indexes & constraints
- Appointment: unique(DoctorId, StartTime) filtered `IsDeleted=false AND Status<>Cancelled`
- Appointment: index(PatientId, StartTime)
- User: unique Email; Doctor: unique LicenseNo
- `RowVersion` concurrency token on Appointment
- Global query filter `!IsDeleted` on all entities
- Enums stored as strings; Prescription.FileSize ≤ 5242880

## 2. Base Entity
```csharp
public abstract class BaseEntity {
  public Guid Id {get;set;}
  public DateTime CreatedAt {get;set;}
  public string? CreatedBy {get;set;}
  public DateTime? UpdatedAt {get;set;}
  public string? UpdatedBy {get;set;}
  public bool IsDeleted {get;set;}
  public DateTime? DeletedAt {get;set;}
  public string? DeletedBy {get;set;}
}
```

## 3. DTO Examples
```
RegisterRequest   { fullName, email, password, phone }
LoginRequest      { email, password }
AuthResponse      { accessToken, refreshToken, expiresIn, role }
CreateAppointment { doctorId, startTime, reason }
AppointmentDto    { id, doctor, patient, startTime, endTime, status }
PrescriptionDto   { id, fileName, contentType, size, uploadedAt }
PagedResult<T>    { items, page, pageSize, total }
```

## 4. Validation Rules
| Field | Rule |
|---|---|
| email | required, valid format, unique |
| password | ≥8, upper, lower, digit, symbol |
| phone | E.164 / 10-digit Indian mobile |
| startTime | future, within working hours, aligned to slot |
| reason | ≤500 chars |
| file | ext pdf/jpg/jpeg/png, ≤5MB, magic bytes match |
| pageSize | 1–50 |

## 5. Appointment State Machine
```
Pending → Confirmed → Completed
   │          │
   └──────────┴→ Cancelled      Confirmed → NoShow
```
Doctors/receptionists may confirm/complete/no-show; patients may cancel only.

## 6. Authorization Matrix
| Action | Admin | Doctor | Recept. | Patient |
|---|---|---|---|---|
| Manage doctors | ✔ | ✖ | ✖ | ✖ |
| Book appointment | ✔ | ✖ | ✔ | ✔ (self) |
| View appointments | all | own | all | own |
| Update status | ✔ | own | ✔ | cancel own |
| Upload prescription | ✔ | ✔ | ✖ | ✔ (own) |
| Download prescription | ✔ | treating | ✖ | own |
| Restore deleted | ✔ | ✖ | ✖ | ✖ |

## 7. API Conventions
- Routes: `/api/v{version}/{resource}` plural nouns
- Status codes: 200, 201 (+Location), 204, 400, 401, 403, 404, 409 (slot taken), 413, 415, 429
- Error body (ProblemDetails): `type, title, status, detail, traceId, errors{}`
- Paging: `?page=1&pageSize=10&sort=startTime:desc&search=`
- Sunset headers on deprecated versions:
```
Deprecation: true
Sunset: Wed, 01 Jul 2027 00:00:00 GMT
Link: </api/v2/...>; rel="successor-version"
```

## 8. Caching Design
| Data | Strategy | TTL |
|---|---|---|
| Specializations | Redis | 1 h |
| Doctors list | Redis + response cache | 5 min |
| Doctor slots | Redis | 1 min |
| Patient records / prescriptions | Not cached | – |

## 9. Rate-Limit Policies
| Policy | Limit |
|---|---|
| global | 100/min per IP |
| auth | 5/min per IP |
| upload | 10/min per user |

## 10. File Storage Design
`uploads/{yyyy}/{MM}/{guid}.{ext}`; DB stores original name, stored name, content type, size. Download sets `Content-Disposition` and `X-Content-Type-Options: nosniff`.

## 11. Logging Design
Levels: Information for requests, Warning for validation/auth failures, Error for exceptions. Enrich with `CorrelationId`, `UserId`, `Role`. Sinks: Console, rolling file, Seq.

## 12. Seed Data
Roles; admin (from env); 5 specializations; 3 doctors; 5 patients; sample appointments (dev only).

## 13. Testing Design
Unit: services, validators. Integration: WebApplicationFactory + Testcontainers (Postgres, Redis) – booking conflict, IDOR, upload rejection, rate-limit 429, soft delete.
