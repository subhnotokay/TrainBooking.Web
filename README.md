# TatkalFair

TatkalFair is an ASP.NET Core MVC prototype for fair, FIFO train-seat allocation. It uses .NET 10, Entity Framework Core, and SQL Server. The existing project/assembly is still named `BusBooking.Web`; the application branding and workflows are maintained in that project rather than creating a second application.

## Requirements

- .NET 10 SDK
- Docker Desktop (SQL Server 2022 runs as an amd64 container under emulation on Apple Silicon)
- EF Core CLI 10 (`dotnet tool install --global dotnet-ef --version 10.*` if not already installed)

## Local setup

Choose a strong local SQL Server password and keep it in your shell environment or a local, untracked secrets manager. Do not commit it.

```sh
export MSSQL_SA_PASSWORD='replace-with-a-strong-local-password'
docker compose up -d sqlserver

export ConnectionStrings__DefaultConnection="Server=localhost,1433;Database=TatkalFair;User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True;"
dotnet ef database update
```

Create the first administrator account once after migrations are applied. The bootstrap command hashes the password, creates an administrator, and exits; it does not print the password.

```sh
export BootstrapAdmin__Email='admin@example.test'
export BootstrapAdmin__Password='replace-with-a-unique-password-of-at-least-12-characters'
dotnet run -- --bootstrap-admin
```

Unset the bootstrap variables after the administrator has been created. Start the website over HTTPS:

```sh
dotnet run --launch-profile https
```

The database connection string is intentionally not stored in `appsettings.json`. Set `ConnectionStrings__DefaultConnection` for both migration commands and application startup.

To stop SQL Server while retaining its database volume, run `docker compose down`. To intentionally remove the local database volume as well, run `docker compose down --volumes`.

## Implemented workflows

- Cookie authentication with ASP.NET Core password hashing, registration, login, logout, and administrator-role authorization.
- Database-backed station/train/schedule administration and train search by route, date, and running days.
- Authenticated queue joining with cryptographically generated unique tokens, duplicate-active-entry protection, and live FIFO position calculated using `JoinedAt` and `QueueEntryId`.
- Admin-triggered allocation in a serializable transaction; seat uniqueness is protected by a filtered unique index for active allocations.
- Passenger details, hashed, expiring demo OTP verification, PNR booking, booking history, cancellation, and UPI/card/net-banking demo payment outcomes.
- Admin views for users, train data, schedules, queues, allocation rounds, bookings, suspicious activity, and activity logs.
- Rule-based flags for repeated queue-join attempts and repeated failed verification codes.

After administrator bootstrap, add stations, trains, and schedules from the dashboard. Running days accept `Daily` or comma-separated weekday abbreviations such as `Mon,Wed,Fri`.

## Database and verification

EF Core migrations are under `Migrations/`. Apply them with `dotnet ef database update` after setting the connection string. The initial migration creates the complete application schema. Before applying it to any pre-existing database, take a backup and compare the live schema with the migration; this repository previously had no migration history, so an existing manually provisioned database may need a reviewed baseline/adoption migration rather than a direct initial update. New schema changes should be made in the models/context and captured in a new migration.

Build the application with:

```sh
dotnet build
```

The demo OTP is shown to the signed-in user in the verification page because no email/SMS provider is configured. Demo payments never contact a gateway or process real money; the user explicitly selects simulated success or failure. A cancellation of a paid booking records a demo refund. This prototype does not implement external notifications, multi-passenger/group bookings, real payment/refund processing, or production-grade account recovery and rate limiting.
