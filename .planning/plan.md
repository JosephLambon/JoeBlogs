# JoeBlogs — Personal Blog Implementation Plan

## Problem Statement

Build a personal blog application hosted on Azure, with a public-facing blog for readers and a private admin backend for CRUD operations on posts/tags. The admin area must be secured so only the owner can access it.

## Technical Decisions

| Decision              | Choice                                      |
|-----------------------|---------------------------------------------|
| Framework             | Blazor Web App (Interactive Server)         |
| .NET Version          | .NET 10 (LTS)                               |
| Database              | Neon Postgres (free tier, external) + EF Core |
| Authentication        | Microsoft Entra ID (Azure AD)               |
| Content Format        | Markdown (Markdig library for rendering)    |
| Hosting               | Azure App Service (Free F1 tier → upgrade later) |
| Test Framework        | xUnit + bUnit (Blazor component testing)    |
| TDD Approach          | Red/Green/Refactor                          |
| CI/CD                 | GitHub Actions                              |
| Features (v1)         | Posts, Tags/Categories                      |

## Cost Estimate (Monthly)

| Resource                                  | Estimated Cost   |
|-------------------------------------------|------------------|
| Azure App Service (F1 Free tier)          | **$0**           |
| Neon Postgres (Free tier, external)       | **$0**           |
| Microsoft Entra ID (Free tier)            | **$0**           |
| **Total (v1 hosting)**                    | **$0/mo**        |
| **Total (production, B1 App Service + custom domain/TLS)** | **~$13/mo** |

> **Cost optimisation notes:**
> - Neon free tier: 0.5 GB storage, 191 compute-hours/month, auto-suspends after 5 min idle (cold-start <1s). No card required.
> - App Service F1 is free; upgrade to B1 (~$13/mo) only when custom domain + SSL is needed.
> - Entra ID free tier covers single-tenant admin auth at no cost (up to 50k MAU).
> - Blazor Server requires persistent SignalR — rules out edge/serverless (Vercel, Netlify). App Service F1 is the cheapest viable host.

## High-Level Architecture

### System Architecture (Azure)

```
┌─────────────────────────────────────────────────────────────────────┐
│                          AZURE CLOUD                                │
│                                                                     │
│  ┌──────────────────────────────────────────────────────────────┐   │
│  │              Azure App Service (F1 Free → B1 Prod)          │   │
│  │                                                              │   │
│  │  ┌────────────────────────────────────────────────────────┐  │   │
│  │  │              JoeBlogs.Web (Blazor Web App)             │  │   │
│  │  │                                                        │  │   │
│  │  │   ┌─────────────────┐    ┌──────────────────────────┐  │  │   │
│  │  │   │  Public Pages   │    │   Admin Pages (Private)  │  │  │   │
│  │  │   │                 │    │                          │  │  │   │
│  │  │   │  - Home         │    │  - Dashboard             │  │  │   │
│  │  │   │  - Blog List    │    │  - Create/Edit Post      │  │  │   │
│  │  │   │  - Blog Post    │    │  - Manage Tags           │  │  │   │
│  │  │   │  - About        │    │  - Delete Post           │  │  │   │
│  │  │   │                 │    │                          │  │  │   │
│  │  │   └─────────────────┘    └──────────┬───────────────┘  │  │   │
│  │  │                                     │                  │  │   │
│  │  └─────────────────────────────────────┼──────────────────┘  │   │
│  │                                        │                     │   │
│  └────────────────────────────────────────┼─────────────────────┘   │
│                                           │                         │
│                         ┌─────────────────▼──────────────────┐      │
│                         │      Microsoft Entra ID            │      │
│                         │      (Authentication)              │      │
│                         │                                    │      │
│                         │  - Single tenant (owner only)      │      │
│                         │  - Admin role enforcement          │      │
│                         └────────────────────────────────────┘      │
│                                                                     │
│                                                                     │
└────────────────────────────────────┬────────────────────────────────┘
                                     │ pooled connection (PgBouncer)
                                     │ SSL Mode=Require
                                     ▼
   ┌──────────────────────────────────────────────────────────────┐
   │          Neon Postgres (external, free tier, EU)            │
   │          auto-suspend after 5 min idle, cold-start <1s      │
   │                                                              │
   │   ┌──────────┐  ┌──────────┐  ┌──────────────────────────┐  │
   │   │  Posts    │  │   Tags   │  │      PostTags (join)     │  │
   │   └──────────┘  └──────────┘  └──────────────────────────┘  │
   │                                                              │
   └──────────────────────────────────────────────────────────────┘

         ┌──────────────┐                ┌──────────────┐
         │   Reader     │ ── HTTPS ──▶   │  Public Blog │
         │  (Browser)   │                │    Pages     │
         └──────────────┘                └──────────────┘

         ┌──────────────┐                ┌──────────────┐
         │   Admin      │ ── Entra ──▶   │  Admin       │
         │  (Owner)     │    Auth        │    Pages     │
         └──────────────┘                └──────────────┘
```

### Application Architecture (Clean Architecture)

Dependencies point inwards. `tests/JoeBlogs.Architecture.Tests` enforces the rule.

```
┌─────────────────────────────────────────────────────────────────┐
│                        JoeBlogs.Web                             │
│     (Blazor Web App — static SSR public pages, Interactive      │
│      Server admin pages; composition root in Program.cs)        │
│                                                                 │
│   Components/Pages/   Components/Admin/   Components/Forms/     │
│   ├── Home, BlogPost  └── PostEditor      └── FluentValidation- │
│   ├── TagPage, Tags                           Validator         │
│   └── Admin/ (Dashboard, Posts, NewPost, EditPost, Tags)        │
│   Markdown/MarkdownRenderer (Markdig + HtmlSanitizer)           │
│                                                                 │
│   Depends on: JoeBlogs.Application (+ Infrastructure in         │
│               Program.cs only)                                  │
└─────────────────────┬───────────────────────────────────────────┘
                      ▼
┌─────────────────────────────────────────────────────────────────┐
│                    JoeBlogs.Application                         │
│   Interfaces/          Services/         DTOs/                  │
│   ├── IPostService     ├── PostService   (CreatePostDto, …)     │
│   ├── ITagService      └── TagService                           │
│   ├── IPostRepository  Validation/ (FluentValidation)           │
│   └── ITagRepository   ServiceResult<T>, AddApplication()       │
│                                                                 │
│   Depends on: JoeBlogs.Domain                                   │
└─────────────────────┬───────────────────────────────────────────┘
                      ▼
┌─────────────────────────────────────────────────────────────────┐
│                      JoeBlogs.Domain                            │
│   Entities/ Post, Tag, PostTag, PostType                        │
│   Rules/    PostRules, TagRules, Slug, Excerpt, ReadTime        │
│   No dependencies                                               │
└─────────────────────────────────────────────────────────────────┘
                      ▲
┌─────────────────────┴───────────────────────────────────────────┐
│                  JoeBlogs.Infrastructure                        │
│           (Data Layer - EF Core + PostgreSQL)                   │
│   Data/ BlogDbContext, DatabaseInitializer, DatabaseSeeder,     │
│         Migrations/                                             │
│   Repositories/ PostRepository, TagRepository                   │
│   AddInfrastructure()                                           │
│                                                                 │
│   Depends on: JoeBlogs.Application                              │
└─────────────────────────────────────────────────────────────────┘
```

### Data Model

```
┌─────────────────────────┐       ┌─────────────────────┐
│         Posts            │       │        Tags          │
├─────────────────────────┤       ├─────────────────────┤
│ Id          (int, PK)   │       │ Id       (int, PK)  │
│ DisplayInFull (bool)    │       │ Name     (string)   │
│ Title       (string)    │       │ Slug     (string)   │
│ Slug        (string)    │       │ CreatedAt(datetime) │
│ Content     (text/md)   │       └─────────┬───────────┘
│ (PostType is computed)  │                 │
│ IsPublished (bool)      │                 │
│ PublishedAt (datetime?)  │                 │
│ CreatedAt   (datetime)  │       ┌─────────┴───────────┐
│ UpdatedAt   (datetime)  │       │     PostTags         │
└────────────┬────────────┘       ├─────────────────────┤
             │                    │ PostId  (int, FK)   │
             └────────────────────│ TagId   (int, FK)   │
                                  └─────────────────────┘
                                   (Composite PK)
```

### Request Flow

```
  Reader                        Admin (Owner)
    │                               │
    │  GET /blog/my-post            │  GET /admin/posts/edit/1
    │                               │
    ▼                               ▼
┌───────────┐               ┌───────────────┐
│  Public   │               │  [Authorize]  │
│  Static   │               │  Admin Razor  │
│  Page     │               │  Page         │
└─────┬─────┘               └───────┬───────┘
      │                             │
      │                             │ Entra ID validates
      │                             │ token + email allow-list
      ▼                             ▼
┌─────────────────────────────────────────┐
│        PostService (Application)        │
│  - GetPublishedPostsByDay(tag?)         │
│  - GetPublishedPostBySlug(slug)         │
│  - CreatePost(dto)  [admin only]        │
│  - UpdatePost(dto)  [admin only]        │
│  - DeletePost(id)   [admin only]        │
└────────────────┬────────────────────────┘
                 │
                 ▼
┌─────────────────────────────────────────┐
│      PostRepository (Infrastructure)    │
│      EF Core → Neon Postgres (Npgsql)   │
└─────────────────────────────────────────┘
```

## Solution Structure

```
JoeBlogs/
├── src/
│   ├── JoeBlogs.Domain/           # Entities and business rules (no dependencies)
│   ├── JoeBlogs.Application/      # Services, DTOs, validators, repository interfaces
│   ├── JoeBlogs.Infrastructure/   # EF Core DbContext, repositories, migrations
│   └── JoeBlogs.Web/              # Blazor Web App (UI + hosting)
├── tests/
│   ├── JoeBlogs.Domain.Tests/          # Entity and rule unit tests
│   ├── JoeBlogs.Application.Tests/     # Service and validator unit tests
│   ├── JoeBlogs.Infrastructure.Tests/  # Repository contracts on SQLite + PostgreSQL (Testcontainers)
│   ├── JoeBlogs.Web.Tests/             # bUnit component tests
│   └── JoeBlogs.Architecture.Tests/    # Layer-dependency rules (NetArchTest)
├── .github/
│   ├── agents/                    # Custom Copilot agents
│   │   └── update-docs.agent.md
│   └── workflows/                 # deploy.yml, infra.yml
├── .planning/                     # Implementation plan, walkthrough, architecture review
│   ├── plan.md
│   └── walkthrough.md
├── Dockerfile                     # Multi-stage build for Blazor Web App
├── docker-compose.yml             # App + PostgreSQL services with health check
├── .env.example                   # Placeholder environment variables for Docker
├── JoeBlogs.slnx
├── AGENTS.md                      # AI agent instructions (updated with every change)
├── README.md                      # Project readme (AI-generated disclaimer)
└── .gitignore
```

## TDD Strategy (Red/Green/Refactor)

Every feature follows this cycle:

1. **RED** — Write a failing test first (xUnit for services, bUnit for components)
2. **GREEN** — Write the minimum code to make the test pass
3. **REFACTOR** — Clean up while keeping tests green

Test coverage targets:
- **Domain layer**: Unit tests for entity behaviour and rules (Slug, Excerpt, ReadTime)
- **Application layer**: Unit tests for all service methods and validators (repositories mocked)
- **Infrastructure layer**: Repository contract tests run on in-memory SQLite and on PostgreSQL via Testcontainers (which also applies the real migrations)
- **Web layer**: bUnit tests for key Blazor components (application services mocked)
- **Architecture**: NetArchTest rules for layer dependencies

Key testing libraries:
- `xUnit` — test framework
- `bUnit` — Blazor component testing
- `Moq` — mocking for isolation
- `FluentAssertions` — readable assertions
- `Microsoft.EntityFrameworkCore.Sqlite` — in-memory SQLite for integration tests
- `Testcontainers.PostgreSql` — throwaway PostgreSQL for integration tests
- `NetArchTest.Rules` — architecture tests

## Implementation Phases

### Phase 0: Project Scaffolding
- Create .NET solution and project structure
- Set up AGENTS.md and README.md
- Configure solution references and NuGet packages
- Initial Git commit

### Phase 1: Core Domain (TDD)
- Define domain models (Post, Tag, PostTag)
- Define repository interfaces (IPostRepository, ITagRepository)
- Define DTOs
- Implement PostService with full TDD
- Implement TagService with full TDD

### Phase 2: Infrastructure / Data Layer (TDD)
- Create BlogDbContext with EF Core
- Implement PostRepository (TDD with in-memory DB)
- Implement TagRepository (TDD with in-memory DB)
- Create initial EF Core migration
- Seed data for development
- Create `Dockerfile` for the Blazor Web App
- Create `docker-compose.yml` with:
  - `app` service — builds and runs JoeBlogs.Web
  - `db` service — PostgreSQL container (official `postgres` image) with health check
  - App depends on `db`, connection string injected via environment variables (no secrets in file — use `.env` which is gitignored)
- Provide a `.env.example` with placeholder values so developers know what to set
- Verify the full stack runs locally: `docker compose up` → app starts, EF migration applies, seed data loads, blog is browsable at `http://localhost:5000`

### Phase 3: Public Blog UI
- Create main layout and navigation
- Home page with latest posts
- Blog list page with tag filtering
- Individual blog post page (Markdown rendering)
- Mobile-responsive layout (768px breakpoint) across all UI components
- bUnit tests for components

### Phase 4: Admin Backend (TDD)

Phase 4 is sliced into smaller PRs. Each slice is independently shippable
behind the auth boundary established in 4a.

#### Phase 4a — Auth scaffolding + admin dashboard skeleton
- Add `Microsoft.Identity.Web` + `Microsoft.Identity.Web.UI` NuGet packages
- Configure Entra ID OIDC + cookie auth in `Program.cs`
- `AdminOnly` authorization policy backed by an email allow-list
  (allow-list from config; real values via `dotnet user-secrets` locally and
  Azure App Service config in production — never committed)
- `CascadingAuthenticationState` registered in DI; `AuthorizeRouteView` in `Routes.razor`
- `LoginDisplay` component in the site header (sign in / sign out)
- `/admin/dashboard` skeleton page guarded by `[Authorize(Policy = "AdminOnly")]`
- Tests:
  - `EmailAllowListHandler` unit tests
  - bUnit dashboard tests (authorized vs. not authorized vs. anonymous)
  - bUnit `LoginDisplay` tests (anonymous vs. signed in)
- README: document local Entra setup + user-secrets keys

#### Phase 4b — Admin post list + delete
- `/admin/posts` list page (drafts + published) with delete confirmation
- bUnit tests covering list, empty state, and delete confirmation flow

#### Phase 4c — Post create
- `/admin/posts/new` with Markdown editor (style chosen at start of 4c)
- Form validation, tag picker, draft/publish toggle
- bUnit tests for form rendering, validation, and submission

#### Phase 4d — Post edit
- `/admin/posts/edit/{id}` reusing the PostEditor component from 4c
- bUnit tests for edit pre-population and update flow

#### Phase 4e — Tag management
- `/admin/tags` page with create + delete (with confirmation)
- bUnit tests

### Phase 5: Azure Deployment (Free-Tier — App Service F1 + Neon)

**Goal:** ship to fully-free infrastructure. App Service F1 + Neon Postgres + Entra ID Free = $0/mo. No code changes beyond connection string.

**Free-tier constraints (accept these):**
- *App Service F1*: 60 min CPU/day, 1 GB RAM, no custom-domain TLS (use `*.azurewebsites.net`), no Always-On (cold-start ~5–10s after ~20 min idle), single instance.
- *Neon Free*: 0.5 GB storage, 191 compute-hours/month, auto-suspend after 5 min idle (cold-start <1s), 1 project, 10 branches, no card.

**Critical files to modify:**

| File | Change |
|------|--------|
| `src/JoeBlogs.Web/appsettings.json` | No structural change — `ConnectionStrings:BlogDb` stays as the single config key |
| App Service config (Azure portal / IaC) | Set `ConnectionStrings__BlogDb` env var to Neon **pooled** URI (`?sslmode=require&Trust Server Certificate=true`) |
| `.github/workflows/ci.yml` (new) | Build + test on PR |
| `.github/workflows/deploy.yml` (new) | Build, test, `dotnet publish`, deploy to App Service via publish profile (`AZURE_WEBAPP_PUBLISH_PROFILE` secret) or OIDC, on push to `main` |
| `src/JoeBlogs.Infrastructure/Data/BlogDbContext.cs` | No change — `UseNpgsql` works identically against Neon |
| `src/JoeBlogs.Web/Program.cs` | Verify migration path uses `await context.Database.MigrateAsync()` (not `EnsureCreatedAsync`) so schema versioning works against Neon |
| `README.md` | Add "Deploying to Azure F1 + Neon" section |

**Implementation steps:**

1. **Provision Neon**
   - Sign up at neon.tech (GitHub SSO, no card)
   - Create project `joeblogs` in `eu-west-2` (London — co-located with App Service UK South; ~1-3ms DB RTT vs ~15-20ms from Frankfurt, multiplied per EF query/request)
   - Copy **pooled** connection string (PgBouncer required — Neon free has connection limits and Blazor Server `IDbContextFactory` opens many short-lived connections)
   - Format: `Host=ep-xxx-pooler.eu-west-2.aws.neon.tech;Database=neondb;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true;Pooling=true;Maximum Pool Size=10`

2. **Provision Azure App Service F1**
   - Resource group `rg-joeblogs` in **UK South** (London — must match Neon `eu-west-2` for low DB RTT)
   - App Service Plan: F1 (Free), Linux, .NET 10, region **UK South**
   - Web App: `joeblogs-<unique>`
   - Configuration → set:
     - `ConnectionStrings__BlogDb` = Neon pooled URI
     - `AzureAd__TenantId`, `AzureAd__ClientId`, `AzureAd__Domain` (from Entra app registration)
     - `AzureAd__ClientSecret` (from Entra)
     - `Admin__AllowedEmails__0` = `joe.lambon@ecclesiastical.com`
     - `ASPNETCORE_ENVIRONMENT` = `Production`
   - Enable HTTPS only

3. **Entra ID app registration**
   - Tenant: personal Microsoft account tenant (free)
   - Redirect URI: `https://joeblogs-<unique>.azurewebsites.net/signin-oidc`
   - Front-channel logout URL: `https://joeblogs-<unique>.azurewebsites.net/signout-callback-oidc`
   - Single tenant
   - Client secret → store in App Service config as `AzureAd__ClientSecret`

4. **EF Core migration on first boot**
   - Confirm `Program.cs` calls `MigrateAsync()` then `DatabaseSeeder.SeedAsync` against Neon
   - First deploy creates schema + seeds initial tags/posts

5. **GitHub Actions CI/CD**
   - `ci.yml` (PR): `dotnet restore` → `dotnet test`
   - `deploy.yml` (push to `main`): `dotnet restore` → `dotnet test` → `dotnet publish -c Release` → `azure/webapps-deploy@v3`

6. **Update README**
   - Document Neon signup → create project → copy pooled URI → set App Service env var
   - Note free-tier limits (cold-start, compute-hours)

**Verification:**

1. **Local sanity** — `dotnet run --project src/JoeBlogs.Web` with `ConnectionStrings__BlogDb` env var pointed at Neon → home page loads, tags render
2. **Migration** — fresh Neon DB → first request triggers schema creation + seeding → `/blog` shows seeded posts
3. **Auth** — visit `https://joeblogs-<unique>.azurewebsites.net/admin/posts` → Entra redirect → sign in → allow-list check passes → admin renders
4. **Cold start** — wait 20 min idle, hit home page, confirm app warms within ~10s
5. **Neon auto-suspend** — leave idle 10 min, refresh, confirm DB resumes (<1s) and posts still load
6. **CI** — open PR, confirm `ci.yml` runs tests; merge to `main`, confirm `deploy.yml` ships and `/` returns 200
7. **Cost check** — Azure Cost Management shows $0; Neon dashboard shows usage well under free quotas

**Out of scope (future):**
- Custom domain + TLS → requires App Service B1 (~$13/mo); revisit if blog goes public
- Application Insights → free tier exists (5 GB/mo) but optional for v1
- CDN / static asset offload → not needed at F1 traffic levels
- Backup strategy → Neon has 7-day point-in-time restore on free tier (document, no action)

### Phase 6: About & Contact Pages
- Add `/about` page (`Components/Pages/About.razor`) with hardcoded Razor markup — short bio, what the blog is, links into the blog
- Add `/contact` page (`Components/Pages/Contact.razor`) with static contact details (mailto link, GitHub, optional social links). No form, no backend.
- Update `SiteHeader.razor` to point the header `about` and `contact` links at `/about` and `/contact` respectively (currently `href="#"`)
- Ensure both pages adopt the existing `MainLayout` and inherit responsive styling at the 768px breakpoint
- bUnit tests for both pages (heading present, key links present)
- Update `_Imports.razor` if a new namespace is needed (likely not — pages live in existing `Components/Pages/`)

### Phase 7: End-to-End Testing (Playwright) — ✅ done
> Implemented in `tests/JoeBlogs.E2E.Tests`. Instead of a deployed app or the Docker stack, the tests host the real `Program.cs` on Kestrel (`WebApplicationFactory`) over a Testcontainers PostgreSQL, which keeps them hermetic in CI. Entra ID is stubbed at its edges (fake IdP metadata + a test-only cookie sign-in); there is no About page, so only Contact is covered. CI: `.github/workflows/tests.yml`, called by `deploy.yml`.

- Add `JoeBlogs.E2E.Tests` project using **Playwright for .NET** (`Microsoft.Playwright`)
- ~~Configure Playwright to run against the deployed app (or local Docker stack via `docker compose up`)~~ — hosts the app in-process on Kestrel instead (see note above)
- Write E2E tests for:
  - **Public blog**: home page loads, post list renders, individual post renders with Markdown content
  - **Navigation**: clicking between pages, tag filtering works, ~~About +~~ Contact reachable from header (no About page exists)
  - **Admin**: login flow via Entra ID (mocked at its edges), create/edit/publish/unpublish/delete post round-trip, tags, sign-out
  - **Responsive**: basic viewport checks (mobile, desktop; no tablet-specific layout exists — the only breakpoint is 768px)
- Add Playwright test run to GitHub Actions CI pipeline (headless Chromium)
- Document how to run Playwright tests locally in README

### Phase 8: Polish & Hardening
- Error handling and 404 pages
- SEO basics (meta tags, OpenGraph)
- ~~Responsive design review~~ (completed in Phase 3)
- Final test sweep

## Key NuGet Packages

| Package | Purpose |
|---------|---------|
| `Markdig` | Markdown → HTML rendering |
| `HtmlSanitizer` | Allow-list sanitising of rendered Markdown |
| `FluentValidation` | Input validation shared by forms and services |
| `Microsoft.Identity.Web` | Entra ID authentication |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | PostgreSQL EF Core provider |
| `Microsoft.EntityFrameworkCore.Tools` | EF Core migrations |
| `bunit` | Blazor component testing |
| `Microsoft.Playwright` | End-to-end browser testing |
| `xunit` | Test framework |
| `Moq` | Mocking |
| `FluentAssertions` | Readable test assertions |
| `Testcontainers.PostgreSql` | PostgreSQL for repository/migration tests |
| `NetArchTest.Rules` | Architecture (layer-dependency) tests |

## Notes & Considerations

- **Local development**: Tests use in-memory SQLite plus a Testcontainers PostgreSQL (Docker required); PostgreSQL in Docker or local install for dev; Neon Postgres (free, external) in staging/prod
- **Markdown security**: Rendered HTML is sanitised (HtmlSanitizer allow-list; YouTube embeds only) to prevent XSS
- **Admin isolation**: The `/admin` route group is entirely behind `[Authorize(Policy = "AdminOnly")]` (Entra ID sign-in + email allow-list)
- **AGENTS.md**: Must be updated with every significant change — describes project structure, conventions, and agent instructions
- **README.md**: Must include disclaimer: code is AI-generated and human-reviewed, built with GitHub Copilot + Claude Opus 4.6
- **.NET 10**: Verify SDK availability; if not yet released, fall back to .NET 9 (current)
- **Cost control**: Phase 5 hosting is $0 — Neon free tier + App Service F1 + Entra ID Free. Upgrade only when custom domain/TLS needed (~$13/mo for B1).
