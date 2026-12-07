# MediCare — Clinic Management & Appointment System

A complete N-Tier ASP.NET Core 8 MVC clinic platform: patients search doctors by
specialization and book appointments, doctors manage schedules / records /
prescriptions, and admins run the whole clinic from a dashboard with analytics.

> **DEPI student project** — demo data only, not for real medical use.
> UI: teal/mint design system (see `src/MediCare.Web/wwwroot/css/site.css` —
> the single source of truth for colours, radii and type). The theme tokens are
> ready for the final UI/UX pass.

## Architecture (N-Tier)

```
MediCare.sln
├── src/MediCare.Web       Presentation layer — ASP.NET Core MVC, Razor views,
│                          controllers, SignalR hub, Identity UI flows
├── src/MediCare.Services  Business logic — Doctor/Appointment/MedicalRecord/
│                          Patient/Notification/Dashboard services, factories,
│                          Twilio + SendGrid stubs, reminder background job
└── src/MediCare.Data      Data access — EF Core DbContext, entities,
                           Repository + Unit of Work, seed data
```

```mermaid
flowchart LR
    Browser --> Web["MediCare.Web (MVC + SignalR)"]
    Web --> Services["MediCare.Services (business rules)"]
    Services --> Data["MediCare.Data (Repository + UoW)"]
    Data --> DB[("SQLite medicare.db<br/>(Azure SQL in prod)")]
```

**Design patterns:** N-Tier architecture, Repository (generic `IRepository<T>` +
`IDoctorRepository` / `IPatientRepository` / `IAppointmentRepository` /
`IMedicalRecordRepository`), Unit of Work (one `SaveChangesAsync` per
transaction), Factory (`AppointmentFactory`, `NotificationFactory`), Dependency
Injection everywhere.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`dotnet --version` → 8.x)
- No SQL Server needed locally — SQLite is the default.

## Run locally

```bash
cd MediCare
dotnet restore
dotnet run --project src/MediCare.Web
# or: cd src/MediCare.Web && dotnet run
```

Then open the URL printed in the terminal (typically `http://localhost:5000` or
`https://localhost:5001`). The SQLite file `medicare.db` is created and seeded
automatically on first start (`EnsureCreated` + `DataSeeder`).

## Seed accounts

| Role | Email | Password |
| --- | --- | --- |
| Admin | admin@medicare.com | Admin123! |
| Doctor | doctor@medicare.com | Doctor123! |
| Patient | patient@medicare.com | Patient123! |

Plus 5 more demo doctors (`doctor2@` … `doctor6@medicare.com` / `Doctor123!`),
a second patient (`patient2@medicare.com` / `Patient123!`), 6 specializations
(Cardiology, Dermatology, Pediatrics, Orthopedics, Neurology, General
Medicine), Mon–Fri 09:00–17:00 working hours, and sample appointments /
medical record / prescription.

## Features by role

- **Patient:** search/filter doctors (specialization, location, availability,
  name), 3-step booking (care → calendar + live slots → notes), appointment
  tabs (Upcoming / Past / Cancelled), reschedule / cancel, medical records
  timeline, prescriptions with print view, profile + reminder preferences
  (e-mail / SMS toggles).
- **Doctor:** dashboard with FullCalendar (day/week/month), confirm / reject /
  complete requests, working-hours editor, vacation days, patient list,
  medical records + prescriptions, document upload (PDF/JPG/PNG ≤ 5 MB).
- **Admin:** dashboard stats, approve / revoke / delete doctors, manage
  patients / specializations / appointments, Chart.js reports (monthly
  appointments, popular doctors & specializations, blood-group demographics,
  revenue), CSV export, clinic settings.

## Real-time & notifications

- **SignalR** hub `/notificationsHub` — doctors get a live toast on a new
  booking; patients get one when an appointment is confirmed / rejected.
- **Reminders** — a background service checks every hour for confirmed
  appointments in ~24 h and sends an in-app notification + e-mail/SMS.
- **Twilio (SMS) / SendGrid (e-mail)** — implemented as **stub/log services**
  (`SmsService`, `EmailService`). With no keys configured (the default) they
  only log what would have been sent, so the app runs with zero setup.
  To send real messages, set `Twilio:Enabled` / `SendGrid:Enabled` to `true`
  and paste real keys in `appsettings.json` (never commit real keys).

## Azure deployment

1. Create an **Azure SQL Database** and an **App Service** (.NET 8).
2. In the App Service → Configuration, set the connection string
   `AzureSqlConnection` (a placeholder lives in `appsettings.json`) and
   switch the provider in `Program.cs` / `DependencyInjection.cs` from
   `UseSqlite` to `UseSqlServer` (or set `ConnectionStrings:DefaultConnection`
   to the Azure SQL string and change the one `UseSqlite` call).
3. For production, replace `EnsureCreated` with EF Core migrations:
   `dotnet ef migrations add Initial --project src/MediCare.Data --startup-project src/MediCare.Web`
   then `dotnet ef database update`.
4. (Optional) Azure SignalR Service + a GitHub Actions / Azure DevOps CI/CD
   pipeline — the app is a standard ASP.NET Core app, so `dotnet publish`
   output deploys as-is.

## Tests / verification done locally

- `dotnet build` — 0 errors.
- App started and home page returned HTTP 200; seeded login works for all
  three demo roles (see `MediCare_Documentation.md` for the check log).

## Project structure (main files)

- `src/MediCare.Data/Models/` — 13 entities incl. `ApplicationUser` (Identity)
- `src/MediCare.Data/Repositories/` — generic + specific repositories, `UnitOfWork`
- `src/MediCare.Data/Seed/DataSeeder.cs` — roles, users, doctors, sample data
- `src/MediCare.Services/Services/` — `DoctorService`, `AppointmentService`
  (conflict detection), `MedicalRecordService`, `DashboardService`,
  `NotificationService`, `ReminderBackgroundService`
- `src/MediCare.Services/Factories/` — `AppointmentFactory`, `NotificationFactory`
- `src/MediCare.Web/Controllers/` — Home, Account, Doctors, Appointments,
  Doctor, Patient, Admin, MedicalRecords, Prescriptions, Notifications
- `src/MediCare.Web/Hubs/NotificationsHub.cs` — SignalR hub
- `src/MediCare.Web/Views/` — 40+ Razor views (public site, patient/doctor/
  admin workspaces, split-screen auth)
- `src/MediCare.Web/wwwroot/css/site.css` — design-system tokens
