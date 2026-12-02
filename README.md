# RoyalVilla

I built and deployed a villa catalog using **ASP.NET Core, PostgreSQL and Docker**. Visitors can browse the catalog, and administrators can update listings through a separate MVC application. I also built the delivery pipeline that tests changes and requests deployment to my VPS.

[Project case study](https://villa.urosvelickovic.dev/Home/Project) · [Browse the demo](https://villa.urosvelickovic.dev/) · [API reference](https://apivilla.urosvelickovic.dev/scalar/)

## Engineering decisions

| Area | What I implemented | Evidence |
| --- | --- | --- |
| .NET | The MVC client calls a versioned REST API. The API enforces the administrator role for catalog changes and handles PostgreSQL persistence through EF Core. | [API controllers](RoyalVilla_API/Controllers) · [MVC client](RoyalVillaWeb/Services/VillaService.cs) |
| Docker | A multi-stage Dockerfile builds separate API and web images. Both run as a non-root user. Compose keeps PostgreSQL on an internal network and stores its data in a named volume. | [Dockerfile](Dockerfile) · [Compose configuration](compose.production.yaml) |
| CI/CD | GitHub Actions builds the solution in Release and runs integration tests against PostgreSQL 17. On `master`, the deployment job calls Dokploy only after those checks pass. | [Workflow](.github/workflows/deploy.yml) · [Integration tests](RoyalVilla.Tests) |
| Operations | Compose waits for the database and API to report healthy before starting their dependents. The API checks database connectivity even when the catalog is empty. | [Database health check](RoyalVilla_API/Data/DatabaseHealthCheck.cs) · [Compose configuration](compose.production.yaml) |

![The RoyalVilla catalog in the MVC client](RoyalVillaWeb/wwwroot/images/project/royalvilla-web.png)

## Architecture

```mermaid
flowchart LR
    Browser[Browser] -->|Cookie session| Web[RoyalVillaWeb\nASP.NET Core MVC]
    Web -->|HTTP + Bearer JWT| API[RoyalVilla_API\nVersioned Web API]
    API -->|EF Core / Npgsql| DB[(PostgreSQL)]
    DTO[RoyalVIlla.DTO\nShared contracts] --> Web
    DTO --> API
```

| Project | Responsibility |
| --- | --- |
| `RoyalVilla_API` | Versioned REST endpoints, JWT authentication, authorization, AutoMapper, EF Core, migrations, OpenAPI, and health checks |
| `RoyalVillaWeb` | MVC controllers, Razor views, cookie authentication, session-backed JWT storage, and API consumption through `HttpClientFactory` |
| `RoyalVIlla.DTO` | Shared villa, amenity, authentication, user, and response contracts |
| `RoyalVilla.Tests` | Integration tests for catalog permissions, account migration, and MVC form and error handling |

### Typical request flow

1. The browser requests the catalog from an MVC controller.
2. The MVC service calls the versioned API through the named `RoyalVillaAPI` HTTP client.
3. When available, the JWT stored in the user's session is attached as a Bearer token.
4. The API authorizes the request and queries PostgreSQL asynchronously through EF Core.
5. AutoMapper converts entities into DTOs wrapped in `ApiResponse<T>`.
6. MVC renders the returned data in a Razor view.

### Authentication and roles

The API returns a seven-day JWT containing the user ID, name, email, and role. The MVC application reads those claims, creates its own authentication cookie, stores the original JWT in session, and forwards that token on later API calls.

- `Customer` and `Admin` users can access the authenticated villa list.
- The API assigns `Customer` to every public registration. An authorized database operator can promote an existing account to `Admin`. The account receives its new role on its next sign-in.
- Guests can read the catalog. Both API versions require `Admin` to create, update, or delete villas and amenities.
- An authenticated non-admin user is redirected to the MVC access-denied page.

## Technology stack

| Area | Technology |
| --- | --- |
| Platform | .NET 10, ASP.NET Core Web API, ASP.NET Core MVC, Razor |
| Data | Entity Framework Core, Npgsql, PostgreSQL 17 |
| API | API Versioning, OpenAPI, Scalar, AutoMapper |
| Security | JWT Bearer authentication, cookie authentication, role claims |
| Delivery | Docker, Docker Compose, health checks, Dokploy, VPS |

## API overview

| Method and route | Purpose | Current access |
| --- | --- | --- |
| `POST /api/auth/register` | Register a user | Public |
| `POST /api/auth/login` | Return a JWT and user details | Public |
| `GET /api/v1/villa` | List villas | Public |
| `GET /api/v1/villa/{id}` | Get one villa | Public |
| `POST /api/v1/villa` | Create a villa | `Admin` |
| `PUT /api/v1/villa/{id}` | Update a villa | `Admin` |
| `DELETE /api/v1/villa/{id}` | Delete a villa | `Admin` |
| `/api/v1/amenities` | List, read, create, update, or delete amenities | Public reads, `Admin` writes |

URL-based API versioning generates separate OpenAPI documents. The v1 villa API contains the working implementation; the v2 villa GET behavior is currently a versioning demonstration and is listed under educational scope below.

Successful and failed API operations use a common response envelope:

```json
{
    "success": true,
    "statusCode": 200,
    "message": "Villas retrieved successfully",
    "data": [],
    "errors": null,
    "timestamp": "2026-08-08T12:00:00Z"
}
```

## Repository layout

```text
RoyalVilla/
├── RoyalVilla_API/          # REST API, EF Core models, migrations, auth
├── RoyalVillaWeb/           # MVC client, Razor views, static assets
├── RoyalVIlla.DTO/          # Shared API contracts
├── .devcontainer/           # GitHub Codespaces configuration
├── compose.yaml             # Local PostgreSQL service
├── compose.production.yaml  # Complete production-style stack
├── Dockerfile               # Multi-stage API and MVC images
└── RoyalVilla.slnx          # .NET solution
```

## Run locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) or Docker Engine with Compose
- Git
- A trusted ASP.NET Core development certificate for local HTTPS

Trust the development certificate once:

```bash
dotnet dev-certs https --trust
```

### 1. Clone and configure

```bash
git clone https://github.com/UrosVel97/RoyalVilla.git
cd RoyalVilla
cp .env.example .env
```

PowerShell equivalent:

```powershell
git clone https://github.com/UrosVel97/RoyalVilla.git
Set-Location RoyalVilla
Copy-Item .env.example .env
```

Set `POSTGRES_PASSWORD` in `.env` to a local development password. Keep the remaining PostgreSQL defaults unless you also update the connection string below.

### 2. Start PostgreSQL

```bash
docker compose up -d postgres
docker compose ps
```

PostgreSQL listens only on `127.0.0.1:5432` and stores its data in the `postgres_data` Docker volume.

### 3. Restore and build

```bash
dotnet tool restore
dotnet restore RoyalVilla.slnx
dotnet build RoyalVilla.slnx --no-restore
```

### 4. Start the API

Use the same password that you placed in `.env`.

PowerShell:

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=royalvilla;Username=royalvilla;Password=<your-password>"
dotnet run --project RoyalVilla_API --launch-profile https --no-build
```

Bash:

```bash
export ConnectionStrings__DefaultConnection='Host=localhost;Port=5432;Database=royalvilla;Username=royalvilla;Password=<your-password>'
dotnet run --project RoyalVilla_API --launch-profile https --no-build
```

The API applies pending EF Core migrations during startup.

### 5. Start the MVC client

Open a second terminal:

```bash
dotnet run --project RoyalVillaWeb --launch-profile https --no-build
```

Local URLs:

| Service | URL |
| --- | --- |
| MVC application | `https://localhost:7271` |
| Project case study | `https://localhost:7271/Home/Project` |
| Scalar API reference | `https://localhost:5050/scalar` |
| Web health check | `http://localhost:5079/health` |
| API health check | `http://localhost:5000/health` |

Stop the API and web processes with `Ctrl+C`. Stop PostgreSQL without deleting its data:

```bash
docker compose down
```

To reset the local database completely, remove the volume as well:

```bash
docker compose down --volumes
```

## Run in GitHub Codespaces

The [Codespaces environment](https://codespaces.new/UrosVel97/RoyalVilla?quickstart=1) includes .NET and PostgreSQL.

1. Open the repository on GitHub.
2. Select **Code** → **Codespaces** → **Create codespace**. Select the branch you want to run before creating it.
3. Wait for the dev container to finish its startup checks.

The container automatically:

1. Starts PostgreSQL in a sibling container.
2. Restores .NET tools and NuGet packages.
3. Builds the complete solution.
4. Starts the API on port `5000`.
5. Applies pending EF Core migrations.
6. Starts the MVC application on port `5079`.

Open the **Ports** panel in VS Code after startup:

- Port `5079` is labeled **RoyalVilla Web** and is configured for public forwarding.
- Port `5000` is labeled **RoyalVilla API** and remains private by default.
- If organization policy makes port `5079` private, right-click it and change **Port Visibility** to **Public** before sharing it.

Codespaces logs are available inside the app container:

```bash
tail -f '/tmp/royalvilla/RoyalVilla Web.log'
tail -f '/tmp/royalvilla/RoyalVilla API.log'
```

The database credentials in `.devcontainer/compose.yaml` are disposable demo credentials and must not be reused in deployment.

## Run the complete stack with Docker

This path builds and runs the MVC application, API, and PostgreSQL together using the production-style Compose file.

1. Copy `.env.example` to `.env`.
2. Set a strong `POSTGRES_PASSWORD`.
3. Set `JWT_SECRET` to an independent secret containing at least 32 bytes.
4. Start the stack:

```bash
docker compose -f compose.production.yaml up -d --build
docker compose -f compose.production.yaml ps
```

The default endpoints are:

- MVC application: `http://127.0.0.1:8080`
- API and Scalar: `http://localhost:5000/scalar`

View logs or stop the stack:

```bash
docker compose -f compose.production.yaml logs -f web api postgres
docker compose -f compose.production.yaml down
```


## Health checks and database migrations

Both applications expose `/health`. The API checks its connection to PostgreSQL, including when the catalog is empty. Docker and the dev container use these endpoints to coordinate startup. The API applies schema migrations on startup and needs permission to create and alter the schema.

Five example villas are seeded by the initial EF Core migration. PostgreSQL data persists across normal container restarts.

On the first startup after upgrading, the API converts existing passwords to ASP.NET Core Identity hashes. Existing users keep their passwords and roles. Take a database backup before upgrading because a downgrade requires restoring the previous data. Review administrator accounts created while public registration allowed role selection.

## Integration tests

Set `ROYALVILLA_TEST_POSTGRES` to a connection string for a local PostgreSQL instance using an account with permission to create databases. The test fixture creates and removes a uniquely named database for each run. It exercises account migration, login, catalog permissions, and villa and amenity writes in both API versions. MVC tests exercise form errors and catalog availability through HTTP.

```powershell
$env:ROYALVILLA_TEST_POSTGRES = 'Host=localhost;Database=postgres;Username=postgres;Password=<local-test-password>'
dotnet test RoyalVilla.slnx --configuration Release
```

## Educational scope

RoyalVilla is a Web API learning and portfolio project. The v2 villa GET handlers demonstrate version routing. Use v1 to read villa records.

Do not use real credentials or personal data with this demo.

## Deployment

The live application uses multi-stage .NET images, PostgreSQL, Docker Compose, health checks, persistent volumes, Dokploy, and HTTPS domains on a self-managed VPS. Production secrets are supplied through environment variables and are not stored in the repository.

### Automatic deployment from GitHub

The [build, test and deploy workflow](.github/workflows/deploy.yml) runs a Release build and integration tests with PostgreSQL on pull requests and pushes to `master`. A successful check on `master` allows the workflow to trigger the Dokploy deployment. The workflow can also be started from the repository's **Actions** tab.

Configure it once in GitHub:

1. Regenerate the webhook in Dokploy if its URL has ever been exposed.
2. Open the GitHub repository and go to **Settings** → **Secrets and variables** → **Actions**.
3. Create a repository secret named `DOKPLOY_WEBHOOK_URL` whose value is the complete Dokploy Compose webhook URL.
4. Ensure the Dokploy application is configured to deploy the `master` branch.
5. Merge or push a change to `master`, then monitor **Actions** → **Build, test and deploy**.

The workflow does not print the webhook URL or store it in this repository. GitHub masks the secret in workflow logs. It forwards the GitHub push payload required by Dokploy and fails unless Dokploy explicitly confirms that the Compose deployment was queued.

