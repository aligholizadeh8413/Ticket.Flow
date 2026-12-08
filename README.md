# BootCamp.HelpDesk

A small support ticket system for a backend bootcamp. Employees submit and follow their own requests, technicians work on assigned tickets, and an administrator manages all tickets and user accounts. The Persian RTL interface adapts the ticketing, portal, and login templates from AioDesk.

## Features and roles

| Role | Ticket access | Allowed actions |
| --- | --- | --- |
| Admin | All tickets | Create, edit, assign, change status, reopen, delete, and manage technician and employee accounts |
| Technician | Assigned tickets | Change status, priority, and category. Edit personal information and password |
| Employee | Own tickets | Create tickets, edit the title and description while a ticket is open, and edit personal information and password |

Each ticket starts open. Moving it to InProgress requires an active assigned technician. Closing records a UTC timestamp. Only the admin can reopen a closed ticket. An active ticket must be reassigned, unassigned if open, or closed before its technician can be deactivated.

## Stack and architecture

.NET 10, ASP.NET Core MVC and API controllers, Razor Views, EF Core 10, SQLite, Vanilla JavaScript and Fetch, cookie authentication, DataAnnotations, and xUnit.

| Path | Responsibility |
| --- | --- |
| `src/BootCamp.HelpDesk.Domain` | User and Ticket entities and enums |
| `src/BootCamp.HelpDesk.Application` | Request and response DTOs, services, rules, and repository contracts |
| `src/BootCamp.HelpDesk.Infrastructure` | EF Core repositories, SQLite migrations, admin seeding, and password hashing |
| `src/BootCamp.HelpDesk.WebApi` | API controllers, Razor pages, authentication, filters, and middleware |
| `tests/BootCamp.HelpDesk.Tests` | Integration scenarios against temporary SQLite databases |
| `documentation` | Persian learning guides and test report |
| `BootCamp.HelpDesk.http` | Runnable API examples for VS Code REST Client |

Domain stands alone. Application depends on Domain. Infrastructure implements Application contracts. WebApi composes the services and translates HTTP requests and results. The service and repositories share one scoped DbContext per request.

SQLite stores users and tickets. The requester is required, the assignee is optional, and both reference Users with restricted deletion. Usernames are normalized and unique. Enum values are stored as strings. Ticket mutations require the current `version` from the last read. A stale version returns 409. Foreign keys, a status check constraint, and assignment triggers protect database integrity.

## Prerequisites

Install a stable **.NET 10 SDK** from [Microsoft](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). On macOS, use Arm64 for Apple Silicon and x64 for an Intel Mac. SDK 10 can coexist with SDK 11. The project's `global.json` accepts stable newer feature bands within .NET 10. Check `dotnet --version` from the project directory.

The same commands work on macOS, Windows, and Linux. No standalone SQLite server is required.

## Installation and first run

Extract the archive and open a terminal in the folder containing `BootCamp.HelpDesk.sln`.

```bash
dotnet --version
dotnet tool restore
dotnet restore
dotnet build
```

Set a private password of **12–128 characters** for the initial `admin` account. On macOS or Linux, this command reads the password without echoing it or putting it in the command history:

```bash
printf 'Initial admin password: '
stty -echo
IFS= read -r HelpDesk__AdminPassword
stty echo
printf '\n'
export HelpDesk__AdminPassword
```

On Windows PowerShell, use:

```powershell
$env:HelpDesk__AdminPassword = [System.Net.NetworkCredential]::new(
    '', (Read-Host 'Initial admin password' -AsSecureString)
).Password
```

Run the application:

```bash
dotnet run --project src/BootCamp.HelpDesk.WebApi
```

Open [localhost:8000](http://localhost:8000) or [127.0.0.1:8000](http://127.0.0.1:8000). Pick one hostname and use it consistently so your browser or HTTP client sends the same cookies. Sign in as `admin` with the password you entered. Create technician and employee accounts from the two tabs on the account management page.

Startup applies pending migrations and creates the admin only when the account does not exist. You can unset the environment variable after the first successful startup. Changing it later does not reset the stored password. The default database is `src/BootCamp.HelpDesk.WebApi/App_Data/helpdesk.db`. Set `ConnectionStrings__HelpDesk` to use another SQLite file. The localhost HTTP configuration is for local use.

## Migrations

Manual migration is optional when using normal startup. In the following commands, `DesignTime` skips the runtime seeder; the EF tool still creates and migrates the database:

```bash
dotnet ef migrations list --project src/BootCamp.HelpDesk.Infrastructure --startup-project src/BootCamp.HelpDesk.WebApi -- --environment DesignTime
dotnet ef database update --project src/BootCamp.HelpDesk.Infrastructure --startup-project src/BootCamp.HelpDesk.WebApi -- --environment DesignTime
```

To add a migration after editing the EF model, run `dotnet ef migrations add MigrationName` with the same project and startup project arguments.

## API reference

| Method and route | Purpose |
| --- | --- |
| GET `/api/auth/csrf` | Obtain the anti-forgery cookie and request token |
| POST `/api/auth/login`, POST `/api/auth/logout`, GET `/api/auth/me` | Start, end, or inspect a session |
| GET/POST `/api/tickets`, GET/PUT/DELETE `/api/tickets/{id}` | List, create, read, edit, and delete tickets |
| PUT `/api/tickets/{id}/assign` | Set an active technician, or pass `null` to unassign where allowed |
| PUT `/api/tickets/{id}/status` | Change status with role and assignment checks |
| GET `/api/tickets/stats` | Count tickets visible to the caller by status |
| GET/POST `/api/users`, GET/PUT `/api/users/{id}`, GET `/api/users/technicians` | Admin account management |
| PUT `/api/users/me`, PUT `/api/users/me/password` | Update the caller's profile or password |

For state-changing requests, send the session cookie if signed in, the anti-forgery cookie, and the token in the `X-CSRF-TOKEN` header. Fetch a new token after signing in or out. The supplied HTTP file shows the sequence. API challenges and denials return 401 and 403 with JSON. A ticket outside the caller's scope returns 404.

For a page of tickets, try `/api/tickets?search=printer&status=Open&page=1&pageSize=10`. Filters include priority, category, assignee id, and, for admin, requester id and site. The API returns `items`, `page`, `pageSize`, `totalCount`, and `totalPages`. Page size is limited to 100. `DELETE` takes `version` as a query parameter; update, assignment, and status changes take it in the JSON body.

## Testing

```bash
dotnet test
```

The xUnit tests use the real MVC pipeline, authentication cookies, anti-forgery, and file-backed SQLite. They cover the four required acceptance scenarios, role isolation, filtering, pagination, session invalidation, and data persistence after restarting the host. See [the test report](documentation/09-test-report.md) for verified scope.

## UI provenance

The original AioDesk `base.html`, `tickets.html`, `portal.html` and `login.html` were adapted to Razor. Their CSS, SVG navigation icons, login banner and logo, and Rokh font assets were reused. The Fetch flows were rewritten for this API, and unsupported navigation, account recovery, third-party sign-in, and device-specific controls were removed. See [the file mapping](documentation/07-aiodesk-comparison.md).

## Git

The archive contains the project source. To start a new repository after extracting it:

```bash
git init -b main
git add .
git diff --cached --stat
git commit -m "Initial BootCamp.HelpDesk project"
```

Add the remote for your new repository and push when ready. Build outputs, the local database, IDE state, and local environment files are ignored. Keep the EF migration source under version control.

## GitHub Pages demo

The `docs/` folder holds a standalone demo of the ticketing UI. Choose the Admin, Technician, or Employee sample role without entering a password. Try creating a ticket as an employee, assigning it as an admin, and updating its status as a technician. Search, filters, pagination, and light and dark mode are available. Reset the demo to restore the fictional records.

The Pages demo stores its data in the current browser. Role selection is simulated, and real authentication, account management, the ASP.NET Core API, and SQLite are available in the local application described above.

1. Push the project to the `main` branch of your GitHub repository.
2. In **Settings → Pages**, set **Source** to **GitHub Actions**.
3. In **Actions**, select **Deploy HelpDesk demo to GitHub Pages** and click **Run workflow** on `main`. Future pushes that change the demo or its workflow deploy automatically.
4. After the run succeeds, use **Settings → Pages → Visit site** for the public URL. If your account has a custom Pages domain, GitHub may show it here.

To try the Pages demo locally, serve `docs/` with any static HTTP server. For example, with Python 3 installed:

```bash
python3 -m http.server 8080 --directory docs
```

Open [localhost:8080](http://localhost:8080). The demo uses relative asset paths and can also be hosted under a repository subpath.
