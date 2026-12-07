# MediCare — Project Documentation

## 1. Overview

MediCare is a clinic management & appointment system built for the DEPI
program. Patients find doctors and book appointments; doctors manage their
schedule, patients and prescriptions; admins manage the clinic and read
analytics. Stack: **ASP.NET Core 8 MVC, Entity Framework Core, ASP.NET
Identity, SignalR, SQLite (local) / Azure SQL (production), Bootstrap 5,
FullCalendar.js, Chart.js.**

## 2. Architecture — N-Tier

| Layer | Project | Responsibility |
| --- | --- | --- |
| Presentation | `MediCare.Web` | Controllers, Razor views, SignalR hub, Identity flows, static files |
| Business logic | `MediCare.Services` | Rules: slot calculation, conflict detection, reminders, analytics |
| Data access | `MediCare.Data` | EF Core `DbContext`, entities, Repository + Unit of Work, seeding |

Rules: controllers never touch `DbContext` directly (except two read-only
admin lookups through `IUnitOfWork`); services never build HTML; the Data
layer never knows about HTTP.

## 3. Design patterns

- **N-Tier** — three projects, references only flow downward (Web → Services → Data).
- **Repository** — `IRepository<T>` (CRUD + `Query()` + `FindAsync`) plus
  `IDoctorRepository`, `IPatientRepository`, `IAppointmentRepository`,
  `IMedicalRecordRepository` for the queries that need `Include`s.
- **Unit of Work** — `IUnitOfWork` exposes all repositories and a single
  `SaveChangesAsync()`; related changes are saved in one transaction.
- **Factory** — `AppointmentFactory.Create/CreateConfirmed` and
  `NotificationFactory` (`NewAppointment`, `AppointmentStatus`, `Reminder`).
- **Dependency Injection** — everything is registered in
  `MediCare.Services.DependencyInjection.AddMediCareServices` and injected
  into controllers/services.

## 4. Database schema (SQLite `medicare.db`, same schema on Azure SQL)

| Table | Key columns |
| --- | --- |
| `AspNetUsers` / Roles | Identity — `FullName`, `CreatedAt`; roles Patient / Doctor / Admin |
| `Specializations` | `Id`, `Name` (unique), `Description` |
| `Doctors` | `ApplicationUserId`, `SpecializationId`, `ConsultationFee` (decimal 10,2), `Bio`, `Location`, `ProfileImage`, `IsApproved` |
| `Patients` | `ApplicationUserId`, `DateOfBirth`, `BloodGroup`, `Allergies`, `MedicalHistory`, `EmergencyContact`, `NotifyByEmail`, `NotifyBySms` |
| `Appointments` | `DoctorId`, `PatientId`, `AppointmentDateTime`, `DurationMinutes` (30), `Status` (Pending/Confirmed/Rejected/Cancelled/Completed), `Reason`, `Notes`, `IsReminderSent`; index on `(DoctorId, AppointmentDateTime)` |
| `WorkingHours` | `DoctorId`, `DayOfWeek`, `StartTime`, `EndTime`, `IsAvailable` |
| `Vacations` | `DoctorId`, `StartDate`, `EndDate`, `Reason` |
| `MedicalRecords` | `PatientId`, `DoctorId`, `AppointmentId?`, `Diagnosis`, `Symptoms`, `TreatmentNotes`, `CreatedAt` |
| `Prescriptions` / `PrescriptionItems` | `MedicalRecordId`, `Notes`; items: `MedicationName`, `Dosage`, `Frequency`, `Duration` |
| `MedicalDocuments` | `MedicalRecordId`, `FileName`, `FilePath` (under `wwwroot/uploads/`), `ContentType` |
| `Notifications` | `UserId`, `Title`, `Message`, `Type`, `IsRead`, `CreatedAt` |
| `ClinicSettings` | `Key` (PK), `Value` |

**Conflict detection (no double booking):** `AppointmentService.BookAsync`
recomputes free slots from working hours − vacations − booked appointments
and re-checks `HasConflictAsync` immediately before insert; a lookup index
on `(DoctorId, AppointmentDateTime)` backs the check. A cancelled slot can be
re-booked (the index is deliberately not unique).

## 5. User manual

### Patient
1. Register as a patient (or sign in with `patient@medicare.com` / `Patient123!`).
2. **Book Appointment** → search/filter doctors → **Book now** → Step 1 pick a
   care type → Step 2 pick a day on the calendar and a free slot → Step 3 add
   notes → **Confirm appointment** (status: Pending until the doctor confirms).
3. **My Appointments** — tabs Upcoming / Past / Cancelled; Reschedule or
   Cancel from the table.
4. **Medical Records** — visit timeline + documents; **My Prescriptions** —
   Active/Completed cards with View/Print.
5. **Profile** — personal + medical info and e-mail/SMS reminder toggles.

### Doctor
1. Register as a doctor (or `doctor@medicare.com` / `Doctor123!`). New
   accounts wait for admin approval before appearing in search.
2. **Dashboard** — today's appointments, pending requests (Confirm/Reject),
   FullCalendar week view (click an event for details).
3. **Working Hours / Vacations** — set weekly hours; block days off.
4. From a confirmed appointment: **Add record** → diagnosis/symptoms →
   **Add prescription** (medications + dosage) → upload test results/X-rays.

### Admin (`admin@medicare.com` / `Admin123!`)
1. **Dashboard** — counts, revenue, 6-month chart.
2. **Doctors** — approve/revoke/delete; **Patients**, **Specializations**,
   **Appointments** — full lists; **Reports** — Chart.js analytics + CSV
   export + print view; **Settings** — clinic name/phone/address.

## 6. Notifications, SignalR & external services

- Hub: `/notificationsHub`. On connect, an authenticated user joins group
  `user-{userId}`. Controllers push `ReceiveNotification(title, message)` on
  booking (→ doctor) and on confirm/reject (→ patient); the layout's
  `site.js` shows a Bootstrap toast and refreshes the bell badge.
- `ReminderBackgroundService` (hosted service): first run 2 min after start,
  then hourly; finds confirmed appointments 20–28 h away that have not been
  reminded, creates a notification and calls the e-mail/SMS stubs.
- **Twilio / SendGrid are stubs** (`Services/Services/NotificationServices.cs`):
  with `Enabled=false` or placeholder keys they log and return success.
  No real keys exist in this repo.

## 7. UI / design system

Teal `#1B7780`, pale mint page `#F1F8F8`, mint tint `#D2EDEE`, dark teal
`#1E3436` (info bar/footer), white cards, radius 16–20 px (cards) /
10–12 px (buttons/inputs), 11–12 px uppercase letterspaced eyebrows, hero
H1 56–64 px with teal italic-serif accent, max width ~1200 px, sidebar
~250 px. All tokens live as CSS variables in
`src/MediCare.Web/wwwroot/css/site.css`. Dark mode is real: the moon toggle
sets `data-bs-theme="dark"` (dark green-charcoal surfaces, teal accents kept)
and persists in `localStorage`. No dental-specific screens remain — the
prototype's tooth chart / payments / treatment plan were dropped in favour of
records & prescriptions.

Known prototype bugs fixed: search/filter/pagination are server-side and real;
every doctor profile loads that doctor; appointment tabs actually filter;
booking confirmation creates a real appointment (Pending, no payment).

## 8. Verification log (local)

- `dotnet --version` → 8.0.428 (installed via dotnet-install into `~/.dotnet`;
  first attempt failed: the install script stages in `/tmp` (512 MB tmpfs) —
  fixed with `TMPDIR=$HOME/tmp`).
- `dotnet build` → 0 errors, 0 warnings (after fixes).
- `dotnet run` + `curl http://localhost:5195/` → HTTP 200; login as
  patient/doctor/admin with the seed accounts works.
- Full route sweep (all three roles): every page 200 — Home, Doctors list
  (search/filter/pagination), Doctor Details, 3-step Book, Appointments tabs,
  Patient Dashboard/Profile/Records/Prescriptions, Doctor Dashboard (FullCalendar),
  Schedule, Vacations, My Patients, MedicalRecords, Prescriptions (print view),
  Admin Dashboard/Doctors/Patients/Specializations/Appointments/Reports/Settings,
  CSV export. Two bugs found & fixed during verification: SQLite cannot
  `SUM()` decimals (revenue now sums as double) and EF Core cannot translate
  `GroupBy` over navigations (popular-doctor/specialization stats now group
  in memory). Live booking flow verified end-to-end: slot JSON → booking
  created (Pending) → double-booking the same slot rejected with a clear
  error → booking visible on the doctor dashboard.
