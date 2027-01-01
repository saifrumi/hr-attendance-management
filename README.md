# HR Attendance Management

Attendance, rostering and branch-coverage system for a company organised as
**zones → branches → employees**.

- API: ASP.NET Core (.NET 11), EF Core, JWT
- UI: Angular 22, Bootstrap 5
- Database: SQL Server (SQLite for development and tests)

## Business rules

| Topic | Rule |
|---|---|
| Executive | 8 h per day, 6 days a week, 1 weekly off |
| Labour | 12 h per day, 6 days a week, 1 weekly off |
| 24/7 branch | Always open |
| Daytime branch | 08:00–23:00, closed one day a week (every employee's weekly off) |
| Head office | General shift 09:00–17:00, executives only, no zone, no coverage rule |
| Presence | An open branch needs at least one executive **and** one labour present |
| Late | More than 10 minutes after shift start |
| Half day | Worked less than half of the standard hours |
| Overtime | Time worked beyond the standard daily hours |
| Rest | At least 8 h between two shifts |
| Check-in window | From 2 h before shift start |
| Missed check-out | A record open for more than 18 h no longer counts as present |

The last executive or labour of an open branch cannot check out until relief has
checked in (`409 Conflict`). An administrator can override this.

### Shifts

| Branch type | Executive (8 h) | Labour (12 h) |
|---|---|---|
| 24/7 | 06–14, 14–22, 22–06 | 06–18, 18–06 |
| Daytime | 08–16, 15–23 | 08–20, 11–23 |
| Head office | 09–17 | — |

### Minimum staff per branch

With six working days per person, `ceil(shifts per day × open days / 6)`:

| Branch type | Executives | Labour |
|---|---|---|
| 24/7 | 4 | 3 |
| Daytime | 2 | 2 |

The roster generator staggers weekly offs and reports any coverage gaps. The first
day of a brand-new 24/7 roster shows a 00:00–06:00 gap because no night shift
precedes it.

## Table design

```mermaid
erDiagram
    Companies ||--o{ Zones : has
    Zones |o--o{ Branches : contains
    Branches ||--o{ Employees : employs
    Employees |o--o| Users : "signs in as"
    Employees ||--o{ RosterEntries : scheduled
    Shifts ||--o{ RosterEntries : uses
    Branches ||--o{ RosterEntries : at
    Employees ||--o{ AttendanceRecords : records
    Branches ||--o{ AttendanceRecords : at
    RosterEntries |o--o{ AttendanceRecords : fulfils
    Employees ||--o{ LeaveRequests : requests

    Companies {
        int Id PK
        string Name
    }
    Zones {
        int Id PK
        int CompanyId FK
        string Code UK
        string Name
    }
    Branches {
        int Id PK
        int ZoneId FK "null for head office"
        string Code UK
        string Name
        string Address
        int OperationType
        int ClosedDay "null for 24/7"
    }
    Employees {
        int Id PK
        int BranchId FK
        string Code UK
        string FullName
        string Phone
        int Type
        int WeeklyOffDay
        date JoinDate
        bool IsActive
    }
    Users {
        int Id PK
        int EmployeeId FK "unique, null for admin"
        string Username UK
        string PasswordHash
        int Role
    }
    Shifts {
        int Id PK
        string Name
        int OperationType
        int EmployeeType
        time StartTime
        int DurationHours
    }
    RosterEntries {
        int Id PK
        int EmployeeId FK "unique with WorkDate"
        int BranchId FK
        int ShiftId FK
        date WorkDate
        datetime StartAt
        datetime EndAt
    }
    AttendanceRecords {
        int Id PK
        int EmployeeId FK "unique with WorkDate"
        int BranchId FK
        int RosterEntryId FK
        date WorkDate
        datetime CheckInAt
        datetime CheckOutAt
        int Status
        int LateMinutes
        int EarlyLeaveMinutes
        int WorkedMinutes
        int OvertimeMinutes
        string Remarks
    }
    LeaveRequests {
        int Id PK
        int EmployeeId FK
        date FromDate
        date ToDate
        string Reason
        int Status
    }
```

All foreign keys use `Restrict`, so HR history is never removed by a cascade.
The SQL Server script is in [`docs/database.sql`](docs/database.sql).

## C# design

| Project | Content |
|---|---|
| `HrAttendance.Domain` | [Entities](backend/src/HrAttendance.Domain/Entities.cs), enums, work policy, roster generator, coverage analyzer, attendance calculator (no dependencies) |
| `HrAttendance.Api` | DbContext, migrations, seeder, services, DTOs, controllers |
| `HrAttendance.Tests` | Policy unit tests and API integration tests |

## Web API

All endpoints except login need `Authorization: Bearer <token>`.

| Method and route | Access | Purpose |
|---|---|---|
| `POST /api/auth/login` | Anonymous | Get a token (rate limited) |
| `GET, POST /api/zones`; `PUT, DELETE /api/zones/{id}` | Admin | Zones |
| `GET, POST /api/branches`; `PUT, DELETE /api/branches/{id}` | Admin | Branches |
| `GET, POST /api/employees`; `GET, PUT /api/employees/{id}` | Admin | Employees (deactivate instead of delete) |
| `GET, POST /api/roster`; `DELETE /api/roster/{id}` | Admin | Roster entries |
| `GET /api/roster/shifts`, `/coverage` | Admin | Shifts and coverage gaps |
| `POST /api/roster/generate` | Admin | Generate a roster |
| `GET /api/attendance`; `PUT /api/attendance/{id}` | Admin | View and correct attendance |
| `POST /api/attendance/{employeeId}/check-in`, `/check-out` | Admin | Record for an employee |
| `GET /api/me/today`, `/roster`, `/attendance` | Employee | Own data |
| `POST /api/me/check-in`, `/check-out` | Employee | Own attendance |
| `GET, POST /api/leaves` | Signed in | Leave requests |
| `POST /api/leaves/{id}/approve`, `/reject` | Admin | Decide leave |
| `GET /api/dashboard/presence`, `/monthly-report` | Admin | Live presence and monthly summary |

In development, Swagger UI is at <http://localhost:5202/swagger>.

## Angular UI

| Page | Access | Purpose |
|---|---|---|
| Dashboard | Admin | Who is present at each branch, with alerts |
| Zones, Branches, Employees | Admin | Organisation setup |
| Roster | Admin | Generate and edit rosters, see gaps |
| Attendance | Admin | Daily records and corrections |
| Report | Admin | Monthly summary |
| Leaves | All | Request and decide leave |
| My attendance | Employee | Check in/out, own roster and history |

## Run locally

Needs the .NET 11 SDK and a Node.js version supported by Angular 22.

API on <http://localhost:5202> (SQLite with demo data):

```bash
cd backend
Seed__AdminPassword='<admin password>' Seed__DemoPassword='<employee password>' \
  dotnet run --project src/HrAttendance.Api
```

UI on <http://localhost:4200> (proxies `/api` to the API), in a second terminal:

```bash
cd frontend
npm ci
npm start
```

Sign in as `admin`, or as an employee using the lowercase employee code
(for example `ex004`). Without `Seed__AdminPassword`, development generates one
and writes it to the API log. Demo employee logins are created only when
`Seed__DemoPassword` is set. Seeding happens on an empty database.

### Tests and builds

```bash
(cd backend && dotnet test HrAttendance.slnx)
(cd frontend && npm run build)
```

## Production configuration

| Setting | Notes |
|---|---|
| `ConnectionStrings__Default` | SQL Server; migrations are applied at startup |
| `Jwt__Key` | Required, at least 32 characters |
| `Seed__AdminPassword` | Required on first run |
| `BusinessTime__TimeZone` | Defaults to `UTC`; set to the company zone, e.g. `Asia/Dhaka` |

To host everything from the API, copy the contents of
`frontend/dist/hr-attendance-web/browser` into the API's `wwwroot`. Use HTTPS.

## Assumptions and limitations

- One company, with all branches in one time zone.
- No biometric device integration, holiday calendar or payroll.
- Users cannot change their own password; an administrator sets it.
- The UI keeps the token in `sessionStorage`.