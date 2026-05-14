# AGENTS.md — JoeBlogs

## Branching & Merge Policy — MANDATORY

> **NEVER commit directly to `main`.** The `main` branch is protected. All changes reach `main` exclusively through pull requests on GitHub.

### Rules

1. **Create a feature branch** before making any changes: `git checkout -b <branch-name>`
2. **Branch naming**: use `<type>/<short-description>` — e.g. `feat/admin-dashboard`, `fix/slug-generation`, `docs/update-readme`.
3. **Commit to the feature branch only.** Never run `git push origin main`.
4. **Push the feature branch** to origin: `git push -u origin <branch-name>`
5. **Open a pull request** on GitHub to merge into `main`. All changes must be reviewed via PR before merging.
6. If you are an AI agent and cannot open a PR, push the branch and inform the user so they can create the PR.

### What This Means for Agents

- At the start of any task that produces code or file changes, check which branch you are on with `git branch --show-current`.
- If you are on `main`, create and switch to a new branch **before** making any changes.
- After completing work, push the branch. Do **not** merge into `main` locally.

## Project Overview

JoeBlogs is a personal blog application built with Blazor Web App (Interactive Server) on .NET 10. It features a public-facing blog with Markdown-rendered posts and tag filtering. Each post has a single `Content` (Markdown) field; the home page renders the body inline up to ~2000 characters and shows a "Read more →" link for anything longer (overridable per post via `DisplayInFull`). Posts are categorised as Long/Short by content length, derived rather than admin-set. Admin backend with Microsoft Entra ID authentication is planned.

## Architecture

**Clean Architecture** with three layers:

- **JoeBlogs.Core** — Domain models, interfaces, DTOs, and services. No external dependencies.
- **JoeBlogs.Infrastructure** — EF Core `IDbContextFactory`, repository implementations, PostgreSQL.
- **JoeBlogs.Web** — Blazor Web App UI layer, pages, components, and DI configuration.

## Solution Structure

```
JoeBlogs/
├── src/
│   ├── JoeBlogs.Core/          # Domain layer (no dependencies)
│   │   ├── Models/             # Post (Content + DisplayInFull, computed PostType), Tag, PostType, PostTag
│   │   ├── Interfaces/         # IPostRepository, ITagRepository, IUnitOfWork
│   │   ├── DTOs/               # PostDto, TagDto, CreatePostDto, etc.
│   │   └── Services/           # PostService, TagService, Excerpt (truncation helper)
│   │       └── Helpers/        # Slug (shared slug generation)
│   ├── JoeBlogs.Infrastructure/ # Data layer (depends on Core)
│   │   ├── Data/
│   │   │   ├── BlogDbContext.cs    # EF Core DbContext with entity configurations
│   │   │   ├── DatabaseSeeder.cs   # Seeds development data (8 tags + 9 posts)
│   │   │   └── Migrations/         # EF Core migrations for PostgreSQL
│   │   ├── Repositories/
│   │   │   ├── PostRepository.cs   # IPostRepository implementation
│   │   │   └── TagRepository.cs    # ITagRepository implementation
│   │   └── UnitOfWork.cs           # IUnitOfWork implementation
│   └── JoeBlogs.Web/           # UI layer (depends on Core + Infrastructure)
│       ├── Authorization/         # Custom authorization plumbing
│       │   ├── AdminOptions.cs        # Bound from "Admin" config section (allow-list)
│       │   ├── EmailAllowListRequirement.cs  # IAuthorizationRequirement marker
│       │   └── EmailAllowListHandler.cs      # Checks signed-in email against allow-list
│       ├── Markdown/              # Shared Markdig pipeline used by PostCard + BlogPost
│       │   └── MarkdownRenderer.cs    # static MarkdownRenderer.Render(source) → HTML string
│       ├── Components/
│       │   ├── Admin/                # Reusable admin components
│       │   │   ├── PostEditor.razor      # Shared post-editor form (title, Markdown content + write/preview, tag picker, DisplayInFull, IsPublished); used by NewPost + EditPost
│       │   │   └── PostEditorModel.cs    # View model bound to PostEditor (Title, Content, DisplayInFull, IsPublished, TagIds)
│       │   ├── Blog/               # Reusable blog components
│       │   │   ├── PostCard.razor       # Post card; renders Markdown for DisplayContent (truncated or full); read more, read time, tags
│       │   │   ├── TagCloud.razor       # Tag cloud with frequency-based sizing
│       │   │   └── TagPill.razor        # Clickable tag pill link
│       │   ├── Layout/             # Layout components
│       │   │   ├── MainLayout.razor     # Public layout (header, 2-col grid → 1-col on mobile, footer)
│       │   │   ├── AdminLayout.razor    # Admin layout (header, full-width main, footer; no sidebar)
│       │   │   ├── Sidebar.razor        # Sidebar with about, tag cloud, elsewhere (hidden on mobile)
│       │   │   ├── SiteHeader.razor     # ASCII masthead (desktop full-width + mobile compact variant) + LoginDisplay
│       │   │   ├── SiteFooter.razor     # Footer with copyright and back-to-top
│       │   │   ├── LoginDisplay.razor   # Sign in / sign out link driven by AuthenticationState
│       │   │   ├── BlazorErrorUI.razor  # Hidden-by-default circuit error banner (shared by both layouts)
│       │   │   └── ReconnectModal.razor # Blazor reconnection dialog
│       │   ├── Pages/              # Routable pages
│       │   │   ├── Home.razor           # / — Published posts grouped by date
│       │   │   ├── BlogPost.razor       # /blog/{Slug} — Markdown-rendered post
│       │   │   ├── TagPage.razor        # /tag/{Slug} — Posts filtered by tag
│       │   │   ├── Tags.razor           # /tags — Full-page tag cloud
│       │   │   ├── NotFound.razor       # /not-found — Custom 404 page
│       │   │   ├── Error.razor          # /Error — Application error page
│       │   │   └── Admin/               # Admin-only pages (behind AdminOnly policy)
│       │   │       ├── Dashboard.razor      # /admin/dashboard — landing page with admin nav (AdminOnly)
│       │   │       ├── Posts.razor          # /admin/posts — list of drafts + published with inline edit + delete (AdminOnly)
│       │   │       ├── NewPost.razor        # /admin/posts/new — wraps PostEditor for the create flow (AdminOnly)
│       │   │       ├── EditPost.razor       # /admin/posts/edit/{id} — wraps PostEditor for the update flow (AdminOnly)
│       │   │       └── AccessDenied.razor   # /admin/access-denied — anonymous; cookie auth's AccessDeniedPath
│       │   ├── App.razor           # HTML document shell
│       │   ├── Routes.razor        # Blazor routing (AuthorizeRouteView with NotAuthorized fallback)
│       │   └── _Imports.razor      # Global using directives (includes Blog + Pages.Admin + auth)
│       ├── wwwroot/               # Static assets (app.css design system)
│       └── Program.cs             # DI registration, auth wiring, auto-migration, seeding
├── tests/
│   ├── JoeBlogs.Core.Tests/    # Unit tests (xUnit + Moq + FluentAssertions) — 60 tests
│   │   └── Services/           # PostServiceTests, TagServiceTests
│   ├── JoeBlogs.Infrastructure.Tests/ # Integration tests (xUnit + FluentAssertions + SQLite) — 46 tests
│   │   ├── SqliteDbContextFactory.cs  # IDbContextFactory<BlogDbContext> test helper
│   │   ├── Data/               # BlogDbContextTests, UnitOfWorkTests
│   │   └── Repositories/       # PostRepositoryTests, TagRepositoryTests
│   └── JoeBlogs.Web.Tests/     # bUnit component tests — 77 tests
│       ├── Authorization/      # EmailAllowListHandlerTests
│       └── Components/         # PostCardTests (truncation/markdown rendering), TagCloudTests, TagPillTests, Layout/{LoginDisplay,BlazorErrorUI}Tests, Pages/Admin/{Dashboard,Posts,NewPost,EditPost,AccessDenied}Tests
├── .github/
│   └── agents/                 # Custom Copilot agents
├── .planning/                  # Implementation plan and walkthrough
├── Dockerfile                  # Multi-stage build for Blazor Web App
├── docker-compose.yml          # App + PostgreSQL services with health check
├── .env.example                # Placeholder environment variables for Docker
├── JoeBlogs.slnx
├── AGENTS.md                   # This file
└── README.md
```

## Security — MANDATORY RULES

> **This is a public repository.** All source code is visible to the internet. Treat every file as if an attacker is reading it.

### No Secrets in Code — Zero Tolerance

- **NEVER** commit connection strings, API keys, passwords, tokens, client secrets, tenant IDs, or any credential to any file in this repository — including source code, config files, comments, tests, scripts, documentation, and CI/CD workflows.
- **NEVER** hardcode real Azure resource names, database hostnames, Entra ID application/client IDs, or subscription IDs. These allow targeted attacks even without passwords.
- **NEVER** use placeholder values that resemble real secrets (e.g. `password123`, `my-real-db.postgres.database.azure.com`). Use clearly fake descriptive placeholders like `<YOUR_CONNECTION_STRING>` or environment variable references.

### Where Secrets Must Live

| Environment | Mechanism |
|-------------|-----------|
| Local development | User Secrets (`dotnet user-secrets`) or environment variables. **Never** `appsettings.json` or `.env` files checked into git. |
| CI/CD (GitHub Actions) | GitHub Actions Secrets (`${{ secrets.NAME }}`). Never inline values in workflow YAML. |
| Azure production | Azure App Service Configuration / Key Vault. Referenced via environment variables at runtime. |

### Configuration File Rules

- `appsettings.json` — May contain **structure only** (keys with empty/placeholder values). Example:
  ```json
  {
    "ConnectionStrings": {
      "BlogDb": ""
    }
  }
  ```
- `appsettings.Development.json` — Same rule. Use empty strings or point to `user-secrets`. **No real values.**
- `.env` files — Already in `.gitignore`. Never remove that rule. Never commit `.env` files.

### Code-Level Security

- **SQL injection**: Always use parameterised queries via EF Core. Never concatenate user input into raw SQL.
- **XSS prevention**: Sanitise all Markdown-rendered HTML before display. Never render raw user HTML.
- **CSRF**: Blazor Server handles antiforgery automatically — do not disable it.
- **Authentication**: All `/admin` routes must be behind `[Authorize]`. Never expose admin functionality without authentication.
- **HTTPS only**: Never configure HTTP-only endpoints in production. Enforce HTTPS redirection.
- **Error messages**: Never expose stack traces, database errors, or internal paths to users. Use generic error pages.
- **Logging**: Never log secrets, tokens, connection strings, or full request bodies containing sensitive data.

### Before Every Commit — Security Checklist

1. `git diff --staged` — scan for anything resembling a secret, connection string, or real infrastructure identifier.
2. No file contains a real hostname, IP address, GUID that maps to a real Azure resource, or credential.
3. All config values that vary per environment are read from environment variables or User Secrets — not from committed files.

**If any secret is accidentally committed, it must be considered compromised. Rotate it immediately — git history is permanent.**

## Conventions

- **TDD**: Every feature follows Red/Green/Refactor. Write failing tests first.
- **Naming**: PascalCase for public members, camelCase for private fields with underscore prefix (`_postRepository`).
- **Async**: All repository and service methods are async (return `Task<T>`).
- **Slugs**: URL-friendly slugs are generated via the `Slug` helper class in `Services/Helpers/Slug.cs` (lowercase, hyphens, no special chars).
- **Post content + truncation**: Posts have a single `Content` (Markdown) field — no separate `Summary`. The home page renders Markdown for each post inline; if `Content.Length > 2000` and `DisplayInFull == false`, the body is truncated at the last whitespace ≤ 2000 chars, suffixed with `" …"`, and a `Read more →` link is shown. Truncation lives in `JoeBlogs.Core.Services.Excerpt.Generate(content, displayInFull, maxChars=2000)`. `Post.PostType` is a computed property on the entity (`Long` if `Content.Length > 2000`, otherwise `Short`) — not stored, not admin-controlled. Admin can opt out of truncation per post via the `DisplayInFull` boolean. Markdig is invoked via `JoeBlogs.Web.Markdown.MarkdownRenderer` (single shared pipeline) from both `PostCard` and `BlogPost`.
- **DTOs**: Domain models are never exposed directly to the UI; always map through DTOs.
- **Nullable reference types**: Enabled project-wide.
- **Entity Framework**: Repositories and UnitOfWork accept `IDbContextFactory<BlogDbContext>` and create/dispose a short-lived context per method (Blazor Server concurrency safety). Read-only methods also use `.AsNoTracking()`.
- **Responsive CSS**: Mobile-first responsive design using `@media (max-width: 768px)` breakpoint across layout and component CSS files. Layout collapses from two-column grid to single-column on mobile, sidebar is fully hidden (`display: none`), header subhead links wrap to a separate line, and component spacing/sizing adapts.
- **Auth model** (Phase 4a): Microsoft Entra ID via `Microsoft.Identity.Web` (OIDC + cookie auth). Admin pages live under `Components/Pages/Admin/` and carry `[Authorize(Policy = "AdminOnly")]`. The `AdminOnly` policy is satisfied by `EmailAllowListHandler`, which checks the signed-in user's `email` / `preferred_username` / `upn` claim (case-insensitive) against `Admin:AllowedEmails` from configuration. Real values for `AzureAd:*` and `Admin:AllowedEmails` are supplied via `dotnet user-secrets` locally and Azure App Service config in production — never committed. When the policy fails, the cookie auth handler's `AccessDeniedPath` is set to `/admin/access-denied`, which renders `Pages/Admin/AccessDenied.razor` (a routable, anonymous-accessible page). Sign-in/sign-out URLs are `/MicrosoftIdentity/Account/SignIn` and `/MicrosoftIdentity/Account/SignOut` (provided by `Microsoft.Identity.Web.UI` controllers, mapped via `app.MapControllers()`).

## Post-Implementation Step — MANDATORY

> After completing **any** implementation task (feature, fix, refactor), you **must** run the `update-docs` agent before pushing the branch.

This ensures all `.md` files (README, AGENTS.md, walkthrough, etc.) stay in sync with the codebase after every change.

### How to Run

- **Copilot Chat / CLI**: invoke the `update-docs` agent (located at `.github/agents/update-docs.agent.md`)
- The agent will audit the codebase, compare it against all `.md` files, and fix any discrepancies.

### Workflow

1. Implement your changes and ensure tests pass.
2. **Run the `update-docs` agent.**
3. Review and commit any documentation updates it produces.
4. Push the branch and open a PR.

## Docker — Keep Up to Date

The repository contains a `Dockerfile` and `docker-compose.yml` for local development (Blazor app + PostgreSQL container). The Docker stack serves the app over **HTTPS** on `https://localhost:8001` (with HTTP `8080` redirecting to HTTPS) using a host-mounted ASP.NET Core dev cert at `${HOME}/.aspnet/https/aspnetapp.pfx`. See README → "Run with Docker" for the cert-generation steps.

### Maintenance Rules

- **After any change** to NuGet packages, project references, target framework, build steps, or `Program.cs` startup configuration — check whether `Dockerfile` still builds correctly. If not, update it.
- **After any change** to environment variables, connection string format, or new services — check whether `docker-compose.yml` and `.env.example` need updating.
- **After any change** to ports, URLs, or HTTPS/cert handling — check that the Entra app registration's redirect URIs still match (currently `https://localhost:5001/signin-oidc` for `dotnet run` and `https://localhost:8001/signin-oidc` for Docker).
- As a quick sanity check, run `docker compose build` to verify the Dockerfile compiles. If it fails, fix it before pushing.
- The `.env` file is gitignored and must **never** be committed. Only `.env.example` (with placeholder values) is tracked.

## Testing

- **Framework**: xUnit
- **Mocking**: Moq
- **Assertions**: FluentAssertions
- **Component tests**: bUnit (Blazor components in isolation, no browser)
- **E2E tests (planned)**: Playwright for .NET (Phase 7 — not yet implemented)
- **Run unit/component tests**: `dotnet test` from solution root

## Key Dependencies

### Installed

| Package | Version | Project | Purpose |
|---------|---------|---------|----------|
| Moq | 4.20.72 | Core.Tests, Web.Tests | Mocking interfaces |
| FluentAssertions | 8.9.0 | Core.Tests, Infrastructure.Tests | Readable assertions |
| FluentAssertions | 8.3.0 | Web.Tests | Readable assertions |
| xunit | 2.9.3 | All test projects | Test framework |
| coverlet.collector | 6.0.4 | All test projects | Code coverage |
| Microsoft.EntityFrameworkCore | 10.0.7 | Infrastructure | ORM framework |
| Microsoft.EntityFrameworkCore.Relational | 10.0.7 | Infrastructure | Relational DB support |
| Microsoft.EntityFrameworkCore.Design | 10.0.7 | Infrastructure, Web | EF Core migrations tooling |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.1 | Infrastructure | PostgreSQL provider |
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.7 | Infrastructure.Tests | In-memory SQLite for integration tests |
| Markdig | 1.1.3 | Web | Markdown rendering |
| bunit | 2.0.33-preview | Web.Tests | Blazor component testing |
| Microsoft.Identity.Web | 4.8.0 | Web | Entra ID OIDC + cookie auth |
| Microsoft.Identity.Web.UI | 4.8.0 | Web | Sign-in / sign-out controllers |
| Microsoft.AspNetCore.DataProtection | 10.0.7 | Web | Explicit pin to patch GHSA-9mv3-2cwr-p262 (transitive 10.0.0 from Identity.Web 4.8.0 was vulnerable) |
| Microsoft.AspNetCore.DataProtection.Abstractions | 10.0.7 | Web | Same — paired with the override above |

### Planned (not yet installed)

| Package | Project | Purpose |
|---------|---------|----------|
| Microsoft.Playwright | E2E.Tests | End-to-end browser testing |
