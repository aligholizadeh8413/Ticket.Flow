# TicketFlow

TicketFlow gives teams one place to submit requests, assign work, and track each ticket through resolution. Employees can see what has happened to their own requests, technicians can focus on their assigned work, and administrators can manage the full queue and its users. The web interface is in Persian and uses a right-to-left layout.

## How a ticket moves through the system

An employee submits a ticket, such as a printer that no longer works. The ticket starts as `Open` with no assignee. An administrator assigns it to an active technician, who can move it to `InProgress` and then `Closed`. Closing records the time in UTC. Only an administrator can reopen a closed ticket.

| Role | Visible tickets | Main actions |
| --- | --- | --- |
| Employee | Their own requests | Submit tickets and edit the title or description while the ticket is open |
| Technician | Tickets assigned to them | Update status, priority, and category |
| Administrator | All tickets | Create, edit, assign, close, reopen, or delete tickets and manage employee and technician accounts |

Users can search titles and descriptions and filter the tickets they are allowed to see. The server applies visibility rules before filtering, counting, and paginating. A ticket needs an active assignee to enter `InProgress`. Edits, assignment, status changes, and deletion require the current ticket version. A stale version returns `409 Conflict` so one user cannot silently overwrite another user's changes.

## How it works

The same application serves Razor views and a JSON API. For example, when a technician changes a ticket's status, the browser sends the requested status and ticket version to the API. The controller reads the signed-in user from the session, the service checks the role, assignment, and requested transition, and the repository saves the change to SQLite through EF Core. The response includes the updated ticket and its new version.

| Layer | Responsibility |
| --- | --- |
| [Domain](src/BootCamp.HelpDesk.Domain) | Defines users, tickets, roles, and ticket statuses. |
| [Application](src/BootCamp.HelpDesk.Application) | Defines DTOs and repository contracts. Services apply ticket and access rules. |
| [Infrastructure](src/BootCamp.HelpDesk.Infrastructure) | Implements repository contracts and owns SQLite, EF Core migrations, and password hashing. |
| [WebApi](src/BootCamp.HelpDesk.WebApi) | Serves the UI and API, authenticates sessions, and turns application results into HTTP responses. |

The server uses cookie-based sessions and requires an anti-forgery token for state-changing requests. SQLite stores users and tickets, with a required requester and an optional technician on each ticket. The project uses .NET 10, ASP.NET Core, EF Core, SQLite, Razor, and vanilla JavaScript.

## Run locally

Install the **.NET 10 SDK** and open a terminal at the repository root, next to `BootCamp.HelpDesk.sln`. On the first run, supply an initial administrator password of **12–128 characters**.

On macOS or Linux:

```bash
printf 'Initial admin password: '; IFS= read -rs HelpDesk__AdminPassword; printf '\n'
export HelpDesk__AdminPassword
dotnet run --project src/BootCamp.HelpDesk.WebApi
```

On Windows PowerShell:

```powershell
$env:HelpDesk__AdminPassword = [System.Net.NetworkCredential]::new(
    '', (Read-Host 'Initial admin password' -AsSecureString)
).Password
dotnet run --project src/BootCamp.HelpDesk.WebApi
```

Open [http://localhost:8000](http://localhost:8000) and sign in as `admin` with the password you entered. Startup applies pending migrations and creates the administrator if it is missing. From the account management page, create one technician and one employee to try the full workflow. The SQLite database is stored in `src/BootCamp.HelpDesk.WebApi/App_Data/` by default.

## Try the browser demo

The standalone demo in [`docs/`](docs/) uses fictional data and lets visitors switch between the three roles without a password. It runs in the browser and stores demo changes locally. To preview it on your machine, run the following command and open [http://localhost:8080](http://localhost:8080).

```bash
python3 -m http.server 8080 --directory docs
```

The [Pages workflow](.github/workflows/pages.yml) publishes the `docs/` folder as a standalone site. Run the full application locally to evaluate authentication, account management, and database persistence.

## API and verification

[BootCamp.HelpDesk.http](BootCamp.HelpDesk.http) contains a runnable sequence for login, ticket creation, filtering, updating, assignment, closing, and deletion. It also shows how to obtain the anti-forgery token. For example, an authenticated client can list its open printer tickets with:

```http
GET /api/tickets?search=printer&status=Open&page=1&pageSize=10
```

Run `dotnet test` from the repository root. The [integration tests](tests/BootCamp.HelpDesk.Tests) exercise the API against a temporary SQLite database. They cover login and disabled accounts, invalid input, role-based access, assignment, status changes, stale versions, and persistence across a restart.
