# MedicalApp

[![CI](https://github.com/TheMysteriousStranger90/MedicalApp/actions/workflows/ci.yml/badge.svg)](https://github.com/TheMysteriousStranger90/MedicalApp/actions/workflows/ci.yml)
[![Docker](https://github.com/TheMysteriousStranger90/MedicalApp/actions/workflows/docker.yml/badge.svg)](https://github.com/TheMysteriousStranger90/MedicalApp/actions/workflows/docker.yml)
[![CodeQL](https://github.com/TheMysteriousStranger90/MedicalApp/actions/workflows/codeql.yml/badge.svg)](https://github.com/TheMysteriousStranger90/MedicalApp/actions/workflows/codeql.yml)

![Screenshot](Screenshots/Screen(1).png)

## Overview

A healthcare appointment system built with **.NET 10** and **gRPC**. Doctors manage weekly schedules from which
bookable time slots are generated; patients book and cancel appointments; doctors complete appointments, which
creates medical records. A Razor Pages web client talks to the gRPC service over TLS.

```
Medical.Client (Razor Pages, :7082)  ──gRPC/TLS (HTTP/2)──►  Medical.GrpcService (:7084)  ──EF Core──►  SQL Server 2022
                                                              health + metrics port: :5006 (dev) / :8080 (containers)
```

## Features

- **Schedules:** doctors define working hours, slot length and validity period; slots are generated and regenerated
  without touching booked ones.
- **Appointments:** patients book a free slot (the fee comes from the doctor), update symptoms and cancel; doctors
  complete appointments. Double booking is prevented with row versions.
- **Medical records:** created when an appointment is completed, with lab results; visible to the patient, the
  treating doctor and administrators only.
- **E-mail notifications:** confirmation of the patient's e-mail address; booking and cancellation e-mails with a
  calendar invite (`.ics`) for the patient and the doctor; reminders 24 h and 2 h before the visit; a notice when the
  visit summary is available. E-mails go only to confirmed addresses and never contain medical data. They are sent
  through a transactional outbox, so an e-mail leaves only after the change is saved and survives SMTP outages.
- **Security:** ASP.NET Core Identity + JWT (HS512), roles and per-caller data scoping (another caller's data
  answers *not found*), account lockout, rate limiting, strict CSP in the web client, no secrets in configuration
  files.
- **Operations:** `grpc.health.v1` and HTTP health checks on a separate management port, structured logs (Serilog,
  JSON), OpenTelemetry traces, metrics and logs with OTLP export.

## Screenshots

![](Screenshots/Screen(2).png)
![](Screenshots/Screen(3).png)
![](Screenshots/Screen(4).png)
![](Screenshots/Screen(5).png)
![](Screenshots/Screen(6).png)
![](Screenshots/Screen(7).png)
![](Screenshots/Screen(8).png)
![](Screenshots/Screen(9).png)
![](Screenshots/Screen(10).png)
![](Screenshots/Screen(11).png)
![](Screenshots/Screen(12).png)
![](Screenshots/Screen(13).png)
![](Screenshots/Screen(14).png)
![](Screenshots/Screen(15).png)
![](Screenshots/Screen(16).png)
![](Screenshots/Screen(17).png)
![](Screenshots/Screen(18).png)
![](Screenshots/Screen(19).png)
![](Screenshots/Screen(20).png)
![](Screenshots/Screen(21).png)
![](Screenshots/Screen(22).png)
![](Screenshots/Screen(23).png)

## Technical Stack

| Area | Technology |
|------|------------|
| Runtime | .NET 10 / C# 14, solution `MedicalApp.slnx`, Central Package Management with lock files |
| RPC | gRPC (`Grpc.AspNetCore`), contract `medical.v1` linted with `buf`, rich errors (`google.rpc.ErrorInfo`, `BadRequest`) |
| Application | Clean Architecture + DDD-lite + CQRS, MediatR 15, FluentValidation 12 |
| Data | EF Core 10, SQL Server 2022, migrations applied by an EF migration bundle |
| Identity | ASP.NET Core Identity + JWT (`JsonWebTokenHandler`) |
| Web client | Razor Pages, generated gRPC clients (`Grpc.Net.ClientFactory`), LibMan for front-end assets |
| Observability | Serilog → OpenTelemetry (traces, metrics, logs), OTLP exporter |
| Tests | xUnit v3 on Microsoft.Testing.Platform, Testcontainers (SQL Server), ArchUnitNET |
| Delivery | Docker (non-root images), Docker Compose, GitHub Actions, CodeQL, Trivy, Dependabot |

## Project Structure

```
src/
  Medical.Domain/          aggregates (Doctor, Patient, Schedule, Appointment, MedicalRecord), value objects, Result/Error
  Medical.Application/     use cases (commands/queries + handlers + validators), ports, MediatR behaviors
  Medical.Infrastructure/  EF Core, repositories, unit of work, read-side queries, Identity, JWT, seeding, migrations
  Medical.Contracts/       proto contract medical.v1 (client and server stubs)
  Medical.GrpcService/     gRPC host: thin service adapters, error mapping, authentication, rate limiting, telemetry
  Medical.Client/          Razor Pages web client
tests/
  Medical.Domain.Tests/                  aggregate invariants
  Medical.Application.Tests/             behaviors and handlers on hand-written fakes
  Medical.ArchitectureTests/             dependency rules
  Medical.Client.Tests/                  web client pages, filters and formatting
  Medical.GrpcService.IntegrationTests/  gRPC end to end against SQL Server in Testcontainers
```

Dependencies point inward: `Domain ← Application ← Infrastructure`, and the host composes them. The architecture
tests enforce it.

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (pinned by `global.json`)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) or another Docker engine: Compose, and the
  integration tests (Testcontainers)
- PowerShell 7 for the certificate script

### Run with Docker Compose

1. Create the certificates: a local root CA plus server and client certificates in `certs/` (git-ignored).

   ```powershell
   pwsh -File makemedicalcerts.ps1
   ```

   Optional: trust the CA in your browser for `https://localhost:7082`:

   ```powershell
   Import-Certificate -FilePath certs\medical-ca.crt -CertStoreLocation Cert:\CurrentUser\Root
   ```

2. Copy `.env.example` to `.env` and fill in the values (SQL Server password, JWT signing key, certificate
   password, SMTP host and sender). `.env` is git-ignored. For Development use `SMTP_HOST=mailpit` and
   `SMTP_FROM=no-reply@medicalapp.local`.

3. Start the stack:

   ```powershell
   # Development: also loads docker-compose.override.yml (demo data, SQL Server on :1433, service on :7084)
   docker compose up -d --build --wait

   # Production-like: no demo data, only the web client is published
   docker compose -f docker-compose.yml -f docker-compose.prod.yml up -d --build --wait
   ```

   The `migrator` container applies the EF Core migrations and exits; the service starts only after it succeeded.
   Then open **https://localhost:7082**. In Development every e-mail lands in Mailpit: **http://localhost:8025**.

### Run locally (without Docker for the apps)

```powershell
# JWT signing key for Development (once)
dotnet user-secrets set "Jwt:SigningKey" "<64+ random bytes, base64>" --project src/Medical.GrpcService

# Terminal 1: gRPC service (Development: migrates and seeds demo data; needs SQL Server, LocalDB by default)
dotnet run --project src/Medical.GrpcService

# Terminal 2: web client
dotnet run --project src/Medical.Client
```

Open **https://localhost:7082**.

### Demo accounts (Development and tests only)

| Role | Email | Password |
|------|-------|----------|
| Administrator | `admin@example.com` | `Admin123!` |
| Doctor | `doctor1@example.com` … `doctor10@example.com` | `Doctor123!` |
| Patient | `patient1@example.com` … `patient5@example.com` | `Patient123!` |

### Tests

```powershell
dotnet test --solution MedicalApp.slnx    # Docker must be running for the integration tests
```

### Database migrations

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/Medical.Infrastructure --startup-project src/Medical.GrpcService --output-dir Persistence/Migrations
dotnet ef database update --project src/Medical.Infrastructure --startup-project src/Medical.GrpcService
```

## Health Checks and Metrics

Health endpoints answer only on the management port (`:5006` in Development, `:8080` for the service and `:8081`
for the client in containers), never on the public HTTPS endpoint.

| Endpoint | Description |
|----------|-------------|
| `GET /health/live` | Liveness: the process is up |
| `GET /health/ready` | Readiness: database (service) or backend `grpc.health.v1` (client) reachable |
| `grpc.health.v1.Health/Check` | gRPC health on the service endpoint |

Telemetry is exported over OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set. For a local backend:

```powershell
docker run --rm -it -p 18888:18888 -p 4317:18889 mcr.microsoft.com/dotnet/aspire-dashboard:latest
```

### E-mail delivery

E-mails leave through the `OutboxMessages` table. A message that fails is retried with a growing pause (1, 2, 4 …
minutes, at most 1 hour) for up to 30 attempts, about one day; every retry checks again that the e-mail is still
current. SMTP problems never make the service unready. Watch these metrics:

- `medical.outbox.messages.processed{medical.outcome="failed"}`: alert on any increase.
- `medical.outbox.oldest_due_age`: seconds the oldest due message has waited; alert when it stays above a few minutes.

After an outage longer than the retry window, put the failed e-mails back in the queue (each is checked again for
being current before it is sent):

```sql
UPDATE OutboxMessages
SET Status = 0, Attempts = 0, NotBefore = SYSUTCDATETIME(), LockedUntil = NULL, LastError = NULL
WHERE Status = 4 AND LastError = 'notifications.smtp-unavailable';
```

The service keeps its Data Protection keys (they sign e-mail confirmation links) in the `DataProtectionKeys` table,
encrypted with the server certificate. When the certificate is replaced, links issued in the last 24 hours stop
working; to avoid that, keep the old certificate available for decryption
(`UnprotectKeysWithAnyCertificate`) during the rotation.

## Configuration (containers)

| Variable | Service | Description |
|----------|---------|-------------|
| `ConnectionStrings__DefaultConnection` | service, migrator | SQL Server connection string |
| `Jwt__SigningKey` | service | JWT signing key, at least 64 random bytes (from `TOKEN_SECRET_KEY`) |
| `Jwt__Issuer`, `Jwt__Audience` | service | Token issuer and audience |
| `MediatR__LicenseKey` | service | MediatR license key (optional) |
| `Kestrel__Certificates__Default__Path` / `__Password` | service, client | TLS certificate (`.pfx`) |
| `Backend__Address` | client | gRPC service address |
| `Backend__CaCertificatePath` | client | Root CA the client trusts for the service certificate |
| `DataProtection__KeysPath` | client | Data Protection key ring (a volume; keys encrypted with the certificate) |
| `Email__Host`, `__Port`, `__Security` | service | SMTP server (`SMTP_HOST`, `SMTP_PORT` = 587, `SMTP_SECURITY` = `None` \| `StartTls` \| `SslOnConnect`) |
| `Email__UserName`, `__Password` | service | SMTP credentials (optional; `SMTP_USERNAME`, `SMTP_PASSWORD`) |
| `Email__FromAddress` | service | Sender address (`SMTP_FROM`) |
| `Notifications__AppBaseUrl` | service | Web client URL used for links in e-mails (`APP_BASE_URL`, default `https://localhost:7082`) |
| `Outbox__Enabled` | service | Runs the outbox processor that sends e-mails (default `true`) |

## CI/CD

| Workflow | Trigger | What it does |
|----------|---------|--------------|
| **CI** | push/PR to `develop`, `master` | Locked restore, `dotnet format`, build (warnings as errors), EF model drift check, tests with coverage; `buf` lint, format and breaking-change check |
| **Docker** | push/PR to `develop`, `master` | Builds the migrator, service and client images, smoke-tests the compose stack, scans the images with Trivy |
| **CodeQL** | push/PR + weekly | Static security analysis (`security-extended`) |
| **Dependabot** | weekly | NuGet, GitHub Actions, Docker and Compose updates |

## Contributing

Contributions are welcome. Please fork the repository and create a pull request targeting the `develop` branch.

## Author

Bohdan Harabadzhyu (Bogdan Garabagiu)

## License

[MIT](LICENSE)

## YouTube Review

<details>
<summary>Watch Video Review</summary>

[![YouTube](http://i.ytimg.com/vi/NF1lHzmazgs/hqdefault.jpg)](https://www.youtube.com/watch?v=NF1lHzmazgs)
</details>
