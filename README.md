# JoeBlogs

A personal blog application built with Blazor Web App (.NET 10), featuring a public-facing blog with Markdown-rendered posts, tag filtering, and a warm editorial design.

> [!NOTE]
> All code is AI-generated using Claude Opus 4.6 and human-reviewed. Please evaluate accordingly before reusing any part of it.

## Features

- **Public blog** — Browse posts, filter by tags, read Markdown-rendered articles
- **One content field** — Each post has a single Markdown `Content` field. The home page renders it inline up to ~2000 characters; longer posts are truncated at a word boundary with a `Read more →` link. Long/Short categorisation is derived from content length, not admin-set.
- **DisplayInFull override** — Admins can opt a long post out of truncation so its full Markdown renders inline on the home page
- **PostgreSQL** — EF Core with `IDbContextFactory` for Blazor Server concurrency safety
- **Docker** — Multi-stage Dockerfile and Docker Compose with PostgreSQL 17
- **Mobile-responsive** — Responsive layout at 768px breakpoint across all UI components
- **Admin auth scaffolding** — Microsoft Entra ID sign-in/sign-out, `/admin/*` gated by an email allow-list policy
- **Admin post list + delete** — `/admin/posts` lists drafts and published posts with inline delete confirmation
- **Admin post create** — `/admin/posts/new` form for title, Markdown content, tag picker, DisplayInFull override, and draft/publish toggle
- **TDD** — Full test coverage using xUnit, Moq, FluentAssertions, and bUnit

### Planned

- **Admin editorial UI** — Edit existing posts; manage tags (Phases 4d–4e)

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL (local or Azure Flexible Server), **or** [Docker Desktop](https://www.docker.com/products/docker-desktop/) for container-based development

### Run Locally

```bash
dotnet build
dotnet test
dotnet run --project src/JoeBlogs.Web
```

### Run with Docker

The Docker stack serves the app over HTTPS, so you need a trusted ASP.NET Core dev certificate exported as a PFX file. Generate it once on the host:

```bash
mkdir -p ${HOME}/.aspnet/https
dotnet dev-certs https -ep ${HOME}/.aspnet/https/aspnetapp.pfx -p <YOUR_HTTPS_PASSWORD>
dotnet dev-certs https --trust   # one-time prompt to trust the cert
```

Then configure environment variables and start the stack:

```bash
cp .env.example .env             # fill in POSTGRES_PASSWORD and ASPNETCORE_HTTPS_PASSWORD (must match the cert password above)
docker compose up --build        # app at https://localhost:8001 (http://localhost:8080 redirects to https)
```

The Docker stack runs the Blazor app (HTTPS on `8001`, HTTP redirect on `8080`) and a PostgreSQL 17 container. EF Core migrations and seed data are applied automatically in development mode. The PFX is mounted read-only into the container at `/https/aspnetapp.pfx`.

> **Entra ID redirect URI**: when running under Docker, your Entra app registration must include `https://localhost:8001/signin-oidc` as an additional Web redirect URI (alongside the `https://localhost:5001/signin-oidc` used by `dotnet run`).

## Local Entra ID Setup (Admin Auth)

`/admin/*` is protected by Microsoft Entra ID sign-in plus an email allow-list. To use the admin area locally, register an Entra app and supply the values via `dotnet user-secrets` (never commit them):

1. In the Azure portal, register a new application:
   - Supported account types: **single tenant**
   - Redirect URI (Web): `https://localhost:5001/signin-oidc`
   - Front-channel logout URL: `https://localhost:5001/signout-callback-oidc`
2. Note the **Tenant ID**, **Client ID**, and your tenant **Domain** (e.g. `contoso.onmicrosoft.com`).
3. From the repo root, set user secrets for the Web project:

   ```bash
   cd src/JoeBlogs.Web
   dotnet user-secrets init
   dotnet user-secrets set "AzureAd:TenantId" "<your-tenant-guid>"
   dotnet user-secrets set "AzureAd:ClientId" "<your-app-client-id>"
   dotnet user-secrets set "AzureAd:Domain"   "<your-tenant-domain>"
   dotnet user-secrets set "Admin:AllowedEmails:0" "<your-email@your-tenant>"
   ```
4. Run the app and visit `/admin/dashboard` — anonymous traffic is sent to Microsoft sign-in; authenticated users not on the allow-list see the **Not authorised** page.

In production these values come from Azure App Service Configuration / Key Vault, again referenced via environment variables — never committed.

## Deploying to Azure Container Apps + Neon

Hosting is **Azure Container Apps** (App Service F1 was abandoned — new
subscriptions ship with 0 App Service VM quota; Container Apps uses a separate
serverless quota that is available by default). Neon Postgres (Free) + Entra ID
(Free) unchanged. Cost: a single always-on `0.25 vCPU / 0.5 GiB` replica is
roughly the Container Apps free grant — expect ~$0 to low single digits/mo,
not a hard $0 (scale-to-zero is disabled because Blazor Server circuits are
stateful WebSockets).

Provisioned by Terraform (`infra/`), shipped by `deploy.yml`. The app is
containerised via the existing root `Dockerfile`.

### 1. Provision Neon

1. Sign up at [neon.tech](https://neon.tech) (GitHub SSO, no card).
2. Create project `joeblogs` in **`eu-west-2`** (London — co-located with UK South for low DB RTT).
3. Copy the **pooled** connection string (PgBouncer — Neon Free has connection limits and Blazor Server's `IDbContextFactory` opens many short-lived connections):

   ```
   Host=ep-xxx-pooler.eu-west-2.aws.neon.tech;Database=neondb;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true;Pooling=true;Maximum Pool Size=10
   ```

### 2. Provision infra (Terraform — `infra.yml`)

`terraform/main.tf` creates: resource group → Log Analytics workspace →
Container App Environment → Container App (external ingress on port 8080,
`max=1` replica, per-env `min_replicas`). Secrets (`ConnectionStrings__BlogDb`,
`AzureAd__ClientSecret`) become Container App secrets; the rest are plain env
vars. Run the **Infra (Terraform)** workflow manually (matrix `dev`+`prod`).

### 3. Entra ID app registration (production)

- Single tenant. Redirect URI: `https://<app_name>.<region>.azurecontainerapps.io/signin-oidc`
- Front-channel logout: `https://<app_name>.<region>.azurecontainerapps.io/signout-callback-oidc`
- (Exact FQDN is the `app_url` Terraform output after the first apply.)
- Create a client secret → supplied as `TF_VAR_azuread_client_secret`, never committed.

### 4. Container image (GHCR)

`deploy.yml` builds the `Dockerfile`, pushes `ghcr.io/<owner>/joeblogs:<sha>`
to GitHub Container Registry, then `az containerapp update --image` rolls a
new revision. **Make the GHCR package public** (Packages → joeblogs → Package
settings → Change visibility → Public) so the Container App can pull without
registry credentials — otherwise add a registry credential + PAT secret to the
`azurerm_container_app`.

### 5. Schema & seeding

On startup the app runs `Database.MigrateAsync()` in **all** environments, so the first deploy creates the Neon schema. **Seeding is skipped when `ASPNETCORE_ENVIRONMENT=Production`** — production starts with an empty blog; the owner authors posts via `/admin`. (The dev seeder wipes-and-reseeds when counts drop, which would destroy owner posts.)

### 6. Pipelines (manual only — `workflow_dispatch`)

- **`infra.yml`** — Terraform fmt/init/workspace/validate/plan/apply, matrix `dev`+`prod`, OIDC Azure login.
- **`deploy.yml`** — test → docker build → push GHCR → `az containerapp update`.

Required GitHub config (per-env GitHub Environment: `dev`, `prod` — `deploy.yml` reuses the same names as `infra.yml`, so one federated credential per env covers both):

| GitHub item | Used by | Notes |
|---|---|---|
| Secret `AZURE_CLIENT_ID` / `AZURE_TENANT_ID` / `AZURE_SUBSCRIPTION_ID` | both | OIDC deploy SP |
| Secret `NEON_CONNECTION_STRING` | infra | → `TF_VAR_neon_connection_string` |
| Secret `AZUREAD_TENANT_ID` / `AZUREAD_CLIENT_ID` / `AZUREAD_CLIENT_SECRET` | infra | blog Entra app reg |
| Variable `AZURE_CONTAINERAPP_NAME` | deploy | = Terraform `app_name` output |
| Variable `AZURE_RESOURCE_GROUP` | deploy | = Terraform `resource_group_name` output |
| `GITHUB_TOKEN` (auto) | deploy | GHCR push |

Order: run `infra.yml` → set the two `deploy.yml` variables from its outputs →
make GHCR package public → run `deploy.yml`.

### Notes / limits

- **Replicas per env (`min_replicas`).** **prod = 1** always-on so Blazor Server SignalR circuits survive. **dev = 0** scale-to-zero when idle → ~$0 cost, no scheduler needed; circuits drop on scale-down and the next request cold-starts (acceptable for dev). `max=1` always — single replica inherently pins the circuit (no sticky-session config needed); >1 would need a SignalR backplane.
- **TLS** terminates at Container Apps ingress; the app honours `X-Forwarded-Proto` (see `Program.cs` forwarded-headers config) so HTTPS redirect / OIDC redirect URIs / SignalR use the right scheme.
- **Neon Free**: 0.5 GB storage, 191 compute-hours/mo, auto-suspend after 5 min idle (resume <1s), no card.
- Custom domain + managed TLS on Container Apps is available (free managed cert) if the blog goes public — out of scope for v1.

## Architecture

Clean Architecture with three layers:

- **JoeBlogs.Core** — Domain models, interfaces, services
- **JoeBlogs.Infrastructure** — EF Core `IDbContextFactory`, repositories, PostgreSQL
- **JoeBlogs.Web** — Blazor UI (Interactive Server)

## Tests

165 tests across three test projects (xUnit + Moq + FluentAssertions + bUnit):

- **Core.Tests** — 60 unit tests for domain services, the `Excerpt` truncation helper, and the computed `Post.PostType`
- **Infrastructure.Tests** — 46 integration tests for DbContext (including the `DisplayInFull` round-trip), repositories, and UnitOfWork
- **Web.Tests** — 59 tests covering blog components (`PostCard` Markdown rendering and truncation behaviour), the `EmailAllowListHandler` authorization handler, the admin `Dashboard`, `Posts`, `NewPost`, and `AccessDenied` pages, the `LoginDisplay` component, and the shared `BlazorErrorUI` banner

## License

Private — All rights reserved.
