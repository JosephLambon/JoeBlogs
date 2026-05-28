# JoeBlogs

A personal blog built with Blazor Web App (.NET 10, Interactive Server) — Markdown posts, tag filtering, admin authoring.

> [!NOTE]
> All code is AI-generated with Claude (Opus) and human-reviewed. Evaluate accordingly before reusing.

## How it works

- **One content field per post.** Posts store a single Markdown `Content`. The home page renders it inline up to ~2000 chars; longer posts truncate at a word boundary with a `Read more →` link. "Long" vs "short" is derived from length, not set by an admin. `DisplayInFull` opts a long post out of truncation.
- **Admin area** (`/admin/*`) is gated by Microsoft Entra ID sign-in plus an email allow-list. Authoring (list/create/delete posts) lives here.
- **PostgreSQL via EF Core** using `IDbContextFactory` — required because Blazor Server circuits share state and need per-operation contexts.

## Architecture

Clean Architecture, three projects under `src/`:

| Project | Role |
|---|---|
| `JoeBlogs.Core` | Domain models, interfaces, services |
| `JoeBlogs.Infrastructure` | EF Core, repositories, PostgreSQL |
| `JoeBlogs.Web` | Blazor UI (Interactive Server) |

Tests mirror this under `tests/` (xUnit + Moq + FluentAssertions + bUnit).

## Run locally

```bash
dotnet build
dotnet test
dotnet run --project src/JoeBlogs.Web
```

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download) and a PostgreSQL instance (local, or use Docker below).

## Run with Docker

The stack serves HTTPS, so you need a dev cert exported as PFX first (one-time):

```bash
mkdir -p ${HOME}/.aspnet/https
dotnet dev-certs https -ep ${HOME}/.aspnet/https/aspnetapp.pfx -p <PASSWORD>
dotnet dev-certs https --trust
```

Then:

```bash
cp .env.example .env    # set POSTGRES_PASSWORD + ASPNETCORE_HTTPS_PASSWORD (= cert password above)
docker compose up --build
```

App at https://localhost:8001 (http://localhost:8080 redirects). Migrations and dev seed data apply automatically.

## Admin auth (local)

`/admin/*` needs an Entra app registration. Supply secrets via `dotnet user-secrets` (never commit):

```bash
cd src/JoeBlogs.Web
dotnet user-secrets set "AzureAd:TenantId" "<tenant-guid>"
dotnet user-secrets set "AzureAd:ClientId" "<client-id>"
dotnet user-secrets set "AzureAd:Domain"   "<tenant-domain>"
dotnet user-secrets set "Admin:AllowedEmails:0" "<your-email>"
```

Register the app as **single tenant** with redirect URI `https://localhost:5001/signin-oidc` (add `https://localhost:8001/signin-oidc` too when running under Docker). Authenticated users not on the allow-list see a *Not authorised* page.

## Deployment

Hosted on **Azure Container Apps** + **Neon Postgres**, provisioned by Terraform (`infra/`) and shipped by GitHub Actions (`.github/workflows/`). Two gotchas worth knowing up front:

- **Seeding is skipped in Production** — prod starts empty; the owner authors via `/admin`. (The dev seeder wipes-and-reseeds, which would destroy real posts.)
- **Single replica, no scale-to-zero in prod** — Blazor Server circuits are stateful WebSockets, so prod stays always-on (`min=1`); >1 replica would need a SignalR backplane.

See `docs/` for the pipeline diagrams.

## License

Private — All rights reserved.
