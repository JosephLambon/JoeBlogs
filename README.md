# JoeBlogs

A personal blog built with Blazor Web App (.NET 10) — Markdown posts, tag filtering, admin authoring. Public pages are static server-rendered HTML; the admin area is Interactive Server.

> [!NOTE]
> All code is AI-generated with Claude (Opus) and human-reviewed. Evaluate accordingly before reusing.

## How it works

- **One content field per post.** Posts store a single Markdown `Content`. The home page renders it inline up to ~2000 chars; longer posts truncate at a word boundary with a `Read more →` link. "Long" vs "short" is derived from length, not set by an admin. `DisplayInFull` opts a long post out of truncation.
- **Rendered Markdown is sanitised.** Raw HTML in posts passes through an allow-list sanitiser; only HTTPS YouTube embeds survive as iframes.
- **Stable URLs.** A post's slug follows its title until it is first published, then stays fixed. Clashing post slugs get a `-2` suffix; duplicate tags are rejected.
- **Admin area** (`/admin/*`) is gated by Microsoft Entra ID sign-in plus an email allow-list. Authoring (create/edit/delete posts, manage tags) lives here, with validation shared between the forms and the services (FluentValidation).
- **Feature flags** live under `Features:*` in configuration (`appsettings.json` holds the defaults, all off). `Features:SideBySidePreview` turns on the post editor's Write / Split / Preview modes: Split (the default) shows a live "as published" preview, with the post's URL, beside the Markdown, with optional scroll sync. Turn it on with `dotnet user-secrets set "Features:SideBySidePreview" true` locally, or the `Features__SideBySidePreview=true` environment variable when deployed.
- **PostgreSQL via EF Core** using `IDbContextFactory` — required because Blazor Server circuits share state and need per-operation contexts.

## Architecture

Clean Architecture, four projects under `src/`, dependencies pointing inwards:

| Project | Role |
|---|---|
| `JoeBlogs.Domain` | Entities and business rules (slugs, excerpt, read time, limits). No dependencies. |
| `JoeBlogs.Application` | Use-case services, DTOs, validators, repository interfaces |
| `JoeBlogs.Infrastructure` | EF Core, repositories, migrations, PostgreSQL |
| `JoeBlogs.Web` | Blazor UI, auth, Markdown rendering; `Program.cs` is the composition root |

Tests mirror this under `tests/` (xUnit + Moq + FluentAssertions + bUnit), plus `JoeBlogs.Architecture.Tests`, which fails if a layer takes a forbidden dependency, and `JoeBlogs.E2E.Tests`, which drives the real app in headless Chromium (Playwright) — reading, tag filtering, 404s, Markdown sanitising, and the admin sign-in gate, sign-out, post/tag management and the side-by-side editor.

## Run locally

```bash
dotnet build
dotnet test
dotnet run --project src/JoeBlogs.Web
```

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download) and a PostgreSQL instance (local, or use Docker below). `dotnet test` also needs Docker running: repository tests run against a throwaway PostgreSQL container (Testcontainers) as well as SQLite, and the E2E tests host the app over one too (Chromium is downloaded on their first run; no Entra tenant needed). Without Docker, run `dotnet test --filter "Category!=Postgres&Category!=E2E"`. To run only the browser tests: `dotnet test tests/JoeBlogs.E2E.Tests`.

In Development the app seeds sample posts on start-up, but only into an empty database; it never deletes data.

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

- **Seeding only runs in Development** — every other environment starts empty and the owner authors via `/admin`. Even in Development the seeder only fills an empty database and never deletes anything.
- **Single replica, no scale-to-zero in prod** — the admin pages use Blazor Server circuits (stateful WebSockets), so prod stays always-on (`min=1`); >1 replica would need a SignalR backplane. Public pages are static and hold no circuit.

`tests.yml` runs the full suite (E2E included) on every pull request and push to `main`, and `deploy.yml` calls it first: no image is built unless every test passes. See `docs/` for the pipeline diagrams.

## License

MIT — see [LICENSE](LICENSE).
