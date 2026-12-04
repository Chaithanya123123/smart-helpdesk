# Smart Helpdesk

An IT support ticket system with AI-assisted triage, built to practice **ASP.NET Core**, **Angular** and **CI/CD** end to end.

Customers raise tickets. The AI assistant suggests a category and priority, and writes a one-line summary. Agents work the queue: they assign tickets, change status, add internal notes, find similar solved tickets and send AI-drafted replies. Admins manage roles.

![Ticket detail, agent view](docs/screenshots/ticket-detail-agent.jpg)

| Ticket list (search, filters, paging) | New ticket with AI suggestion | Agent dashboard |
|---|---|---|
| ![](docs/screenshots/ticket-list.jpg) | ![](docs/screenshots/new-ticket-ai.jpg) | ![](docs/screenshots/dashboard.jpg) |

## Tech stack

| Area | Choices |
|---|---|
| Backend | .NET 10 (LTS), ASP.NET Core Web API (controllers), EF Core 10, FluentValidation, JWT bearer auth, ProblemDetails, health checks, rate limiting, OpenAPI + Swagger UI |
| Data | PostgreSQL 17 in Docker and production (EF Core migrations); SQLite for zero-setup local dev and tests |
| AI | Claude via the official Anthropic C# SDK (structured JSON output), with a rule-based fallback behind one interface |
| Frontend | Angular 22: standalone components, signals, `httpResource`, reactive forms, lazy routes, functional guards and interceptors, Angular Material 3 |
| Tests | xUnit (unit + `WebApplicationFactory` integration), Vitest + Angular TestBed, coverage with coverlet / v8 |
| DevOps | Multi-stage Dockerfiles (non-root), docker-compose, GitHub Actions CI + CD to GHCR, Dependabot |

## Architecture

```mermaid
flowchart LR
    subgraph Browser
        UI[Angular SPA<br/>signals · httpResource<br/>auth + error interceptors]
    end

    subgraph "ui container (nginx)"
        NG[static files<br/>/api reverse proxy]
    end

    subgraph "api container (ASP.NET Core)"
        direction TB
        API[Api<br/>controllers · JWT · ProblemDetails<br/>health · rate limits]
        APP[Application<br/>services · DTOs · validators<br/>ports: IApplicationDbContext, ITicketAssistant]
        DOM[Domain<br/>Ticket aggregate · rules<br/>no dependencies]
        INF[Infrastructure<br/>EF Core · JWT · password hashing<br/>Claude + rules assistants]
        API --> APP --> DOM
        INF --> APP
    end

    DB[(PostgreSQL)]
    CLAUDE[[Claude API]]

    UI --> NG --> API
    INF --> DB
    INF -. optional .-> CLAUDE
```

Clean (onion) layering: arrows point inward. `Domain` knows nothing; `Application` holds the use cases and defines interfaces ("ports"); `Infrastructure` implements them; `Api` is only HTTP plumbing and wires everything together in `Program.cs`.

```
smart-helpdesk/
├── backend/
│   ├── src/
│   │   ├── Helpdesk.Domain/          entities, enums, business rules
│   │   ├── Helpdesk.Application/     services, DTOs, validators, interfaces
│   │   ├── Helpdesk.Infrastructure/  EF Core, migrations, JWT, AI assistants, seed data
│   │   └── Helpdesk.Api/             controllers, Program.cs, exception handler
│   ├── tests/
│   │   ├── Helpdesk.UnitTests/       domain rules, services (SQLite in-memory), AI fallback
│   │   └── Helpdesk.IntegrationTests/ full HTTP pipeline with WebApplicationFactory
│   ├── Directory.Build.props         shared settings, analyzers, warnings as errors
│   └── Directory.Packages.props      central NuGet versions
├── frontend/                         Angular app (src/app/core, features, shared, layout)
├── .github/workflows/                ci.yml, cd.yml
└── docker-compose.yml
```

## Features

- **Roles:** Customer, Agent and Admin, enforced in three places: API policies, service checks and Angular route guards.
- **Tickets:** create, edit, search (title, description or #id), filter by status, priority and category, sort, page. Filters live in the URL, so every view can be bookmarked.
- **Workflow:** Open → In progress → Resolved → Closed, with the allowed moves defined in the domain. Assigning a ticket starts work on it. A customer reply reopens a resolved ticket.
- **Comments:** public replies, plus internal notes that customers never see.
- **AI triage:** if the customer leaves category or priority empty, the AI fills them in. The form also has a "Suggest with AI" preview.
- **AI reply drafts:** agents get a draft reply built from the ticket, the conversation and similar solved tickets. The agent always reviews it before sending.
- **Similar tickets:** keyword (Jaccard) similarity against resolved tickets.
- **Dashboard:** active, critical, unassigned and "mine" counts, plus breakdowns by status, priority and category.
- **Admin:** change user roles (but not your own).

## Run it locally

### Option 1: Docker (whole stack, PostgreSQL)

```powershell
docker compose up --build
```

- UI: http://localhost:8080
- API + Swagger: http://localhost:5080/swagger

### Option 2: without Docker (SQLite)

Needs the .NET 10 SDK and Node 24+.

```powershell
cd backend; dotnet run --project src/Helpdesk.Api
```

```powershell
cd frontend; npm install; npm start
```

- UI: http://localhost:4200 (the dev server proxies `/api` to the API on port 5080)
- Swagger: http://localhost:5080/swagger

### Demo accounts

All use the password `Passw0rd!`. The login page has buttons that fill these in.

| Email | Role |
|---|---|
| customer@helpdesk.local | Customer |
| agent@helpdesk.local | Agent |
| admin@helpdesk.local | Admin |

### Turning on Claude (optional)

Without a key, the app uses the built-in keyword rules, so everything still works. To use Claude:

```powershell
cd backend/src/Helpdesk.Api; dotnet user-secrets set "Ai:ApiKey" "<your Anthropic API key>"
```

For Docker, put `ANTHROPIC_API_KEY=...` in a `.env` file (see `.env.example`). The model is set by `Ai:Model` (default `claude-opus-5-5`).

### Tests and checks

```powershell
cd backend; dotnet test
```

```powershell
cd frontend; npm run lint; npm run test:ci; npm run build
```

Current numbers: 51 backend tests (about 89% line coverage, migrations excluded) and 23 frontend tests.

## CI/CD

**`ci.yml`** runs on every pull request and every push to `main`:

| Job | What it does |
|---|---|
| Backend | restore → `dotnet format --verify-no-changes` (formatting + analyzers) → Release build → tests with coverage → coverage summary on the run page, results uploaded |
| Backend on PostgreSQL | fails if the EF model changed without a migration, then starts the API against a real Postgres service container and waits for `/health/ready` |
| Frontend | `npm ci` → ESLint → Prettier check → Vitest with coverage → production build |
| Docker | builds both images (cached with the GitHub Actions cache), no push |
| Compose smoke test | `docker compose up --wait`, then checks the UI, the proxied health endpoint and a real login |

**`cd.yml`** runs after CI passes on `main`, or when you push a `v*.*.*` tag:

- Builds and pushes `ghcr.io/<owner>/smart-helpdesk-api` and `-ui`, tagged `latest`, `sha-<commit>` and semver. It also attaches provenance and an SBOM.
- It builds exactly the commit that CI tested.

**Deployment (optional, off by default).** The `deploy` job connects to a Linux server over SSH and runs `docker compose pull && docker compose up -d` with the new image tags. To turn it on:

1. Put this repo's `docker-compose.yml` and a `.env` in `~/smart-helpdesk` on the server.
2. In GitHub, add the secrets `DEPLOY_HOST`, `DEPLOY_USER` and `DEPLOY_SSH_KEY`, and set the repository variable `DEPLOY_ENABLED=true`.
3. Create a `production` environment with required reviewers, so every deploy waits for a manual approval.

**Dependabot** opens weekly update PRs for NuGet and npm, and monthly ones for GitHub Actions and Docker base images.

## Interview talking points

**Architecture**
- *Why clean layering?* Business rules (`Ticket.ChangeStatus`, `AddComment`) sit in the domain and don't depend on EF or HTTP, so they are tested with plain unit tests. Swapping SQLite for PostgreSQL, or Claude for rules, touches only Infrastructure.
- *Why no MediatR or repository pattern?* Application services plus `IApplicationDbContext` keep it simple. `DbSet` is already a repository and `DbContext` a unit of work. One interface still lets Application stay testable. MediatR has also become a commercial product.
- *Rich domain model:* private setters, a private `_comments` list that EF maps by field, and methods that enforce invariants. For example, you can't assign a ticket to a customer, and a closed ticket can't take comments.

**ASP.NET Core**
- *Error handling:* one `IExceptionHandler` maps exception types to RFC 9457 ProblemDetails (400 validation with field errors, 401, 403, 404, 409 and 422 for business rules). Controllers have no try/catch, and 500s never leak internal messages.
- *Security:* JWT bearer auth with role policies. Customers get **404, not 403**, for other people's tickets, so ticket ids can't be probed. Login returns the same error for an unknown email and a wrong password. Passwords are hashed with PBKDF2 via `PasswordHasher<T>`. Login and the paid AI endpoint are rate limited. Containers run as non-root, and secrets come from user-secrets or environment variables, never the repo.
- *Validation:* FluentValidation in the Application layer, plus matching client-side rules. Server field errors are mapped back onto the Angular form controls.
- *Health checks:* `/health/live` (process is up) and `/health/ready` (database reachable), the split Kubernetes and load balancers expect.
- *Options pattern* with `ValidateOnStart`: the app refuses to start with a weak JWT key.
- *Central Package Management* plus lock files and warnings-as-errors keep builds consistent.

**EF Core**
- Migrations are written for PostgreSQL (the production database). SQLite dev and tests use `EnsureCreated`. CI checks `has-pending-model-changes` and runs the migrations against real Postgres.
- Enums are stored as strings. SQLite needs a converter for `DateTimeOffset` because it can't sort that type natively.
- Reads use `AsNoTracking` and project to DTOs in SQL. There are indexes on the filtered columns.

**AI integration**
- `ITicketAssistant` is a port with two adapters. If the Claude call fails for any reason (network, timeout, rate limit, refusal, bad JSON), the app logs it and falls back to the rules, so **the AI is an enhancement, not a single point of failure**. CI never needs an API key.
- Structured outputs (a JSON schema with enum values) guarantee a parseable category and priority. Ticket text is wrapped in tags and marked as data in the system prompt, which reduces prompt-injection risk.
- A human stays in the loop: AI replies are drafts that the agent edits and sends.

**Angular**
- Standalone components, `OnPush` everywhere (enforced by lint), signals for state (`AuthService.user()`, `isStaff()`), `computed` for derived values, and `httpResource` for reads that re-fetch when their input signals change.
- The URL is the source of truth for list filters, so views are bookmarkable and the back button works.
- Functional interceptors: one adds the token, one handles errors (401 → sign out; others → snackbar with the ProblemDetails message; 400 → left to the form). The functional guards are `authGuard` (with a return URL), `guestGuard` and `roleGuard(...)`.
- Every page is lazy-loaded, and route params bind straight to inputs (`withComponentInputBinding`).
- Tests use Vitest, `HttpTestingController`, and guards run through `TestBed.runInInjectionContext`.

**Testing strategy**
- Domain unit tests for the rules, service tests on in-memory SQLite (closer to production than the EF InMemory provider), and integration tests that boot the real app with `WebApplicationFactory` and test auth, status codes and roles over HTTP. The AI fallback is tested against an unreachable endpoint.

**CI/CD**
- Fast feedback on PRs (`concurrency` cancels outdated runs), real Postgres in a service container, image builds cached with the GitHub Actions cache, and a compose smoke test that exercises the deployed shape.
- Images are built once and tagged by commit SHA, so you deploy exactly what was tested. Rolling back means redeploying the previous `sha-` tag.
- The workflow token has least privilege (`contents: read`; `packages: write` only in CD), and production deploys can require manual approval.

## Possible next steps

- Refresh tokens or an external identity provider (Entra ID, Keycloak)
- Real-time updates with SignalR
- Attachments stored in blob storage
- Embeddings and a vector index (pgvector) for better similar-ticket search
- Playwright end-to-end tests in CI
- OpenTelemetry tracing and metrics
