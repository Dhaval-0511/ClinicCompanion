# Clinic.IntegrationTests

Planned responsibilities. These files will be implemented during backend development.

| Folder | Planned files and responsibility |
|---|---|
| `Fixtures/` | ClinicApiFactory.cs hosts the API for isolated integration tests. |
| `Auth/` | AuthFlowTests.cs checks login, refresh, logout, reset expiry, replay and lockout. |
| `Appointments/` | BookingTests.cs verifies concurrent booking and access control. |
| `Prescriptions/` | PrescriptionTests.cs covers file validation and cross-patient access denial. |
| `Admin/` | RestoreTests.cs checks admin-only restoration and conflicts. |
