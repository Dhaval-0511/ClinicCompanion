# Clinic.Api

Planned responsibilities. These files will be implemented during backend development.

| Folder | Planned files and responsibility |
|---|---|
| `Controllers/V1/` | AuthController.cs exposes account operations. AppointmentsController.cs, DoctorsController.cs and related controllers map requests to application services. |
| `Middleware/` | ExceptionMiddleware.cs and CorrelationIdMiddleware.cs provide consistent errors and request tracing. |
| `Authorization/` | OwnershipHandler.cs verifies patient ownership and treating-doctor access. |
| `Extensions/` | ServiceCollectionExtensions.cs wires up dependencies, CORS, throttling, authentication and Swagger. |
| `Options/` | JwtOptions.cs and UploadOptions.cs bind and validate configuration. |
