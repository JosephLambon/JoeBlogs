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
