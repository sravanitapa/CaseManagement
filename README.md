# Case Management API

[![CI](https://github.com/sravanitapa/CaseManagement/actions/workflows/ci.yml/badge.svg)](https://github.com/sravanitapa/CaseManagement/actions/workflows/ci.yml)

An ASP.NET Core Web API built with Clean Architecture, featuring JWT authentication with refresh token rotation,
role-based authorization, and case notes.

![Clean Architecture](docs/architecture.png)

## Who is this for?

- Developers who want a real-world reference for Clean Architecture in .NET
- Teams building case-tracking or workflow systems (legal, forensic, support)
- Anyone who needs a starter project with authentication, tests, and Docker already in place

## Features

- Clean Architecture: Domain, Application, Infrastructure, and Api layers
- Case management: create, update, list, view, delete, and close cases
- Case notes: add and read notes on a case
- JWT authentication with refresh token rotation (refresh tokens are stored hashed)
- Role-based authorization (Admin / User)
- Startup validation of JWT settings, so a missing or weak signing key stops the app
- Entity Framework Core with PostgreSQL
- .NET Aspire orchestration with health checks and OpenTelemetry
- Global exception handling with ProblemDetails responses
- FluentValidation for request validation
- OpenAPI spec with Scalar interactive docs
- Docker and Docker Compose support
- Unit and integration tests (xUnit)
- Login lockout and rate limiting on authentication endpoints.
- Evidence tracking: add and list evidence for each case (the collector comes from the JWT) and - A case can only be closed once it has evidence.

## Quick start

```bash
git clone https://github.com/sravanitapa/CaseManagement.git
cd CaseManagement
docker compose up --build
```
- API: http://localhost:8080
- Interactive docs: http://localhost:8080/scalar/v1

### Run with .NET Aspire
Set `CaseManagement.AppHost` as the startup project (Docker must be running).

### Prerequisites

- .NET SDK 10.0 or later
- Docker Desktop 
- Visual Studio 2022/2026 (optional)

## Demo credentials (Development only)
On first start in the Development environment, the app creates a default admin:

| Email | Password |
|-------|----------|
| admin@casemanagement.local | Admin123! |

These are **demo credentials for local use only**. They are created only when `ASPNETCORE_ENVIRONMENT=Development`. Change the JWT key and remove the seeded admin before any real deployment.

## Security notes

- **Login lockout:** an account is locked for 5 minutes after 5 failed login attempts. A locked account gets the same 401 response.
- **Rate limiting:** the authentication endpoints allow 10 requests per minute per IP address. You can change this under `RateLimiting` in the settings. Behind a reverse proxy, add forwarded-headers handling so the limiter sees the real client IP; this is not configured yet.
- **HTTPS:** HTTPS redirection and HSTS are expected to be handled by the host or reverse proxy.
- **Tokens:** access tokens are valid for 15 minutes. Refresh tokens are rotated on use and stored only as hashes.

## API overview

| Method | Route | Access |
|--------|-------|--------|
| POST | `/api/auth/register` | Anyone |
| POST | `/api/auth/login` | Anyone |
| POST | `/api/auth/refresh` | Anyone with a valid refresh token |
| POST | `/api/auth/revoke` | Anyone with a valid refresh token |
| POST | `/api/auth/add-role` | Admin |
| GET | `/cases` | Authenticated |
| GET | `/cases/{id}` | Authenticated |
| GET | `/cases/{id}/notes` | Authenticated |
| POST | `/cases` | Admin |
| PUT | `/cases/{id}` | Admin |
| POST | `/cases/{id}/CloseCaseAsync` | Admin |
| DELETE | `/cases/{id}` | Admin |
| POST | `/cases/{id}/notes` | Admin |
| POST | `/cases/{id}/evidence` | Admin | and | GET | /cases/{id}/evidence | Authenticated |

Full details are in the OpenAPI spec: [`docs/openapi.json`](docs/openapi.json)                                                                           

## Try the API

- **Interactive docs:** run the API in Development and open `/scalar/v1`
- **Postman:** import `docs/CaseManagement.postman_collection.json`, run **Login** first (it stores the JWT automatically), then call any case endpoint

## Project Structure

```
CaseManagement
├── aspire
│   ├── CaseManagement.AppHost
│   └── CaseManagement.ServiceDefaults
├── src
│   ├── CaseManagement.Api              # Endpoints, auth setup, exception handling
│   ├── CaseManagement.Application      # Commands, queries, validators, dispatcher
│   ├── CaseManagement.Domain           # Entities and business rules
│   └── CaseManagement.Infrastructure   # EF Core, Identity, token service, migrations
├── tests
│   ├── CaseManagement.Api.Tests
│   ├── CaseManagement.Application.Tests
│   └── CaseManagement.Domain.Tests
├── docs
├── Dockerfile
├── docker-compose.yml
└── CaseManagement.slnx
```

## Technologies Used

- ASP.NET Core (Minimal APIs), Entity Framework Core, PostgreSQL, .NET Aspire
- ASP.NET Identity, JWT, FluentValidation
- Docker, OpenAPI + Scalar, xUnit

## Future Enhancements

- Chain-of-custody log for evidence.
- Logging with Serilog
- Caching
- Azure deployment
- Forwarded-headers configuration for deployments behind a proxy.

## License

License terms will be added before release.
