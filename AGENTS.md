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

JoeBlogs is a personal blog application built with Blazor Web App on .NET 10. Public pages (home, post, tag, tags, contact) are **statically server-rendered** — no SignalR circuit per reader — and missing/draft posts and unknown tags return a real 404 via `NavigationManager.NotFound()`. The admin area (`/admin/*`, Microsoft Entra ID sign-in + email allow-list) uses Interactive Server rendering. The home and tag pages share one posts-by-day feed (`DayFeed`) with no day headings: days are separated by a rust rule, each card shows its date line under the title, and each day's first post gets a drop cap. Each post has a single `Content` (Markdown) field; the home page renders the body inline up to ~2000 characters and shows a "Read more →" link for anything longer (overridable per post via `DisplayInFull`). Posts are categorised as Long/Short by content length, derived rather than admin-set. All rendered Markdown is HTML-sanitised.

## Architecture

**Clean Architecture** with four layers. The dependency rule is enforced by `tests/JoeBlogs.Architecture.Tests` (NetArchTest), not just by convention:

- **JoeBlogs.Domain** — Entities (`Post`, `Tag`, `PostTag`, `PostType`) with behaviour (`Post.Create/Edit/Publish/Unpublish/ChangeSlug`, `IsSlugFrozen`) and rules (`PostRules`/`TagRules` limits, `Slug`, `Excerpt`, `ReadTime`). References nothing.
- **JoeBlogs.Application** — Use cases: `IPostService`/`ITagService` and their implementations, DTOs, repository interfaces, FluentValidation validators, `ServiceResult<T>`, `AddApplication()`. References Domain only (plus FluentValidation and DI abstractions); never EF Core or ASP.NET Core.
- **JoeBlogs.Infrastructure** — EF Core `IDbContextFactory<BlogDbContext>`, repository implementations, migrations, `DatabaseInitializer` (migrate + dev seed), `AddInfrastructure()`. References Application.
- **JoeBlogs.Web** — Blazor Web App UI, auth, Markdown rendering/sanitising. Components depend on Application interfaces only; `Program.cs` is the sole composition root allowed to touch Infrastructure.

## Solution Structure

```
JoeBlogs/
├── src/
│   ├── JoeBlogs.Domain/              # Domain layer (no dependencies)
│   │   ├── Entities/                 # Post (behaviour + computed PostType/IsSlugFrozen), Tag, PostTag, PostType
│   │   └── Rules/                    # PostRules/TagRules (limits), Slug, Excerpt (truncation), ReadTime
│   ├── JoeBlogs.Application/         # Application layer (depends on Domain)
│   │   ├── DTOs/                     # PostDto, PostSummaryDto, PostInputDto → CreatePostDto/UpdatePostDto (records: Copy(), NormalizedTitle), PostForEditDto,
│   │   │                             #   CreateTagDto (NormalizedName), TagDto, PostDayGroupDto, PublishedPostDto, PostNavLinkDto
│   │   ├── Interfaces/               # IPostService (incl. GetSlugPreviewAsync), ITagService (incl. GetTagBySlugAsync), IPostRepository, ITagRepository
│   │   ├── Services/                 # PostService, TagService, TagMapping (Tag → TagDto)
│   │   ├── Validation/               # PostInputValidator (Create/UpdatePostDtoValidator), CreateTagDtoValidator, ValidationRuleSets,
│   │   │                             #   ValidationMessages (messages shared by a validator and a service)
│   │   ├── ServiceResult.cs          # Success / per-field errors / not found
│   │   └── DependencyInjection.cs    # AddApplication(): services, validators, TimeProvider.System
│   ├── JoeBlogs.Infrastructure/      # Data layer (depends on Application)
│   │   ├── Data/
│   │   │   ├── BlogDbContext.cs          # EF Core DbContext with entity configurations
│   │   │   ├── DatabaseInitializer.cs    # InitialiseDatabaseAsync(): migrate; seed only when asked (Development)
│   │   │   ├── DatabaseSeeder.cs         # Dev sample data (8 tags + 9 posts); seeds an empty DB only, never deletes
│   │   │   └── Migrations/               # EF Core migrations for PostgreSQL
│   │   ├── Repositories/
│   │   │   ├── PostRepository.cs         # IPostRepository (single-query tag sync on save, DB neighbours, ExecuteDelete)
│   │   │   └── TagRepository.cs          # ITagRepository
│   │   └── DependencyInjection.cs        # AddInfrastructure(connectionString)
│   └── JoeBlogs.Web/                 # UI layer (depends on Application; Program.cs also wires Infrastructure)
│       ├── Authorization/            # AdminOptions, EmailAllowListRequirement, EmailAllowListHandler
│       ├── Markdown/
│       │   └── MarkdownRenderer.cs   # Shared Markdig pipeline + HtmlSanitizer allow-list (YouTube embeds only)
│       ├── Site/                     # SiteInfo (site name, contact details), Links (/blog and /tag routes + URLs),
│       │                             #   DisplayFormats (card date-line formats + ordinal suffix)
│       ├── Components/
│       │   ├── Admin/
│       │   │   ├── PostEditor.razor      # Shared post form bound to PostInputDto (Create/UpdatePostDto); write/preview, tags, toggles;
│       │   │   │                         #   Write/Split/Preview (Split default), slug preview, scroll sync, auto-save timer
│       │   │   ├── PostEditor.razor.js   # Split-view scroll sync (preview follows the Markdown textarea)
│       │   │   ├── PostPreview.razor     # The live "as published" preview (sanitised Markdown, `preview-` id prefix, tags)
│       │   │   └── PostSaveCoordinator.cs # Plain C#: saved/unsaved values, auto-save policy, one-save-at-a-time; SaveAttempt
│       │   ├── Forms/
│       │   │   └── FluentValidationValidator.cs  # EditForm ↔ FluentValidation bridge; shows service errors via ServerErrors
│       │   ├── Blog/                 # DayFeed (shared posts-by-day feed: day rules, drop cap), PostCard (title, date line, body), TagCloud, TagPill
│       │   ├── Layout/               # MainLayout, WideLayout (no sidebar: admin, /tags, /contact), Sidebar, SiteHeader (#top), SiteFooter (static back-to-top),
│       │   │                         #   LoginDisplay, BlazorErrorUI, ReconnectModal — all statically rendered
│       │   ├── Pages/
│       │   │   ├── Home.razor            # / — published posts by day via DayFeed (static)
│       │   │   ├── BlogPost.razor        # /blog/{Slug} — post + older/newer links; 404 for missing/draft (static)
│       │   │   ├── TagPage.razor         # /tag/{Slug} — posts by day for a tag via DayFeed; 404 for unknown tag (static)
│       │   │   ├── Tags.razor            # /tags — full-page tag cloud (static)
│       │   │   ├── Contact.razor         # /contact
│       │   │   ├── NotFound.razor        # /not-found — Router.NotFoundPage
│       │   │   ├── Error.razor           # /Error
│       │   │   └── Admin/                # AdminOnly + InteractiveServer: Dashboard, Posts, NewPost, EditPost, Tags;
│       │   │                             #   AccessDenied (anonymous; cookie auth's AccessDeniedPath)
│       │   ├── App.razor, Routes.razor, _Imports.razor
│       ├── wwwroot/                  # Static assets (app.css design system: ink links, accent selection, `.jb-prose` Markdown heading scale)
│       └── Program.cs                # Composition root: AddApplication/AddInfrastructure, auth, InitialiseDatabaseAsync
├── tests/
│   ├── JoeBlogs.Domain.Tests/        # Entities + rules (xUnit + FluentAssertions) — 52 tests
│   ├── JoeBlogs.Application.Tests/   # Services, validators, DTOs (Moq repositories, FakeTimeProvider) — 66 tests
│   ├── JoeBlogs.Infrastructure.Tests/ # 75 tests: repository contracts run on SQLite AND PostgreSQL (Testcontainers),
│   │                                 #   migration checks, seeder, DbContext constraints
│   ├── JoeBlogs.Web.Tests/           # bUnit: pages (services mocked), components, PostSaveCoordinator, MarkdownRenderer, DisplayFormats, auth — 198 tests
│   ├── JoeBlogs.Architecture.Tests/  # NetArchTest layer-dependency rules — 6 tests
│   └── JoeBlogs.E2E.Tests/           # Playwright (Chromium) against the real app on Kestrel + PostgreSQL (Testcontainers) — 41 tests
├── .github/
│   ├── agents/                       # Custom Copilot agents (update-docs)
│   └── workflows/                    # tests.yml (PRs, called by deploy), deploy.yml (push to main), infra.yml,
│                                     #   snyk-security.yml (Snyk Code/Open Source/IaC/Container; needs SNYK_TOKEN secret)
├── .planning/                        # Implementation plan, walkthrough, architecture review
├── Dockerfile                        # Multi-stage build for Blazor Web App
├── docker-compose.yml                # App + PostgreSQL services with health check
├── .env.example                      # Placeholder environment variables for Docker
├── JoeBlogs.slnx
├── AGENTS.md                         # This file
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
- **Slugs**: Generated by `JoeBlogs.Domain.Rules.Slug.Generate(text, maxLength)` — lowercase ASCII, hyphens, accents folded, `#`→`sharp` and `+`→`plus` (so "C#" → `csharp`, "C++" → `cplusplus`). Post slugs get a `-2`, `-3`… suffix on clash (`PostService`); a tag whose slug is taken is rejected with a friendly validation message. Because check-then-insert is not atomic, repositories translate unique-index violations on `Posts.Slug` / `Tags.Slug|Name` into `JoeBlogs.Application.Exceptions.DuplicateSlugException`; `PostService` retries with the next free slug (up to 3 attempts) and `TagService` returns the same friendly error. A post's slug follows its title only until it is first published (`Post.IsSlugFrozen`), so editing a published title never breaks links.
- **Post content + truncation**: Posts have a single `Content` (Markdown) field — no separate `Summary`. The home page renders Markdown for each post inline; if `Content.Length > PostRules.LongPostThreshold` (2000) and `DisplayInFull == false`, the body is truncated at the last whitespace ≤ 2000 chars (never inside an HTML tag or comment; a bare `<` such as `x < 5` or `i<n` is not treated as one), suffixed with `" …"`, and a `Read more →` link is shown. Truncation lives in `JoeBlogs.Domain.Rules.Excerpt.Generate(content, displayInFull, maxChars = PostRules.LongPostThreshold)`. `Post.PostType` is a computed property (`Long` above the threshold, otherwise `Short`) — not stored, not admin-controlled. The threshold, title/name/slug lengths live once in `PostRules`/`TagRules` and are used by the entity, EF config, validators and the editor hint. Read time is `ReadTime.Minutes(content)`.
- **Markdown + XSS**: `JoeBlogs.Web.Markdown.MarkdownRenderer.Render` is the single pipeline (Markdig advanced extensions) used by `PostCard`, `BlogPost` and the editor preview. Its output always passes through an `HtmlSanitizer` allow-list: scripts, event handlers, `javascript:` URLs and form controls (`form`, `button`, `select`, `textarea`, non-checkbox `input`) are stripped; URL schemes are limited to http(s), `mailto` and `tel`; inline `style` survives only as `text-align` on table cells (Markdig column alignment); `id` is kept only on headings and Markdig footnotes (`fnref:N`/`fn:N`), never reserved page ids such as `top`/`blazor-*`; `class` keeps only Markdig-generated names (`language-*`, task-list, footnote, …). Markdig media links render as `<video>`/`<audio>`. `<iframe>` survives only for HTTPS `www.youtube.com/embed/…` / `youtube-nocookie.com` / `player.vimeo.com/video/…` with a restricted `allow` list, and iframe-only attributes are removed from other elements. The sanitiser also closes elements a truncated excerpt leaves open.
- **Page logic lives in Application**: pages call `IPostService.GetPublishedPostsByDayAsync(tagSlug?)`, `GetPublishedPostBySlugAsync(slug)` (drafts never returned; older/newer links found in the DB), `GetPostForEditAsync(id)` (a `PostForEditDto`: the form plus the frozen slug) and `ITagService.GetTagBySlugAsync(slug)`. Razor components must not filter drafts, tags, group posts or compute neighbours themselves.
- **Site facts and URLs**: the site name and contact details live in `Site/SiteInfo`, the `/blog/{slug}` and `/tag/{slug}` shapes in `Site/Links` (pages route with `@attribute [Route(Links.PostRoute)]`, links use `Links.Post(slug)`/`Links.Tag(slug)`), and the card date-line formats and ordinal suffix in `Site/DisplayFormats`. Never write these out by hand in a component.
- **Home/tag feed**: `Components/Blog/DayFeed` is the one posts-by-day feed; `Home` and `TagPage` both render it, so never repeat its markup or CSS in a page. Days have no heading: every day after the first gets `2px solid var(--accent)` above it (`.jb-day + .jb-day`), days are `var(--gap-day)` apart, posts within a day are split by a `--rule-soft` line. Each `PostCard` reads title, then a date line (`<time datetime="…">09:14  |  Friday 11<sup>th</sup> December 2026</time>`, built from `DisplayFormats.Time`/`DateBeforeSuffix`/`OrdinalSuffix`/`DateAfterSuffix`), then the body. The first post of each day gets a rust drop cap on its body's opening paragraph — pure CSS in `DayFeed.razor.css` (`.jb-post:first-child .jb-prose > p:first-child::first-letter`), so it applies to excerpts and full bodies and only when the body starts with a paragraph.
- **Links and selection** (`app.css`): links are "ink" links — on hover the underline turns `--accent`, 2px thick, 4px offset (0.2s transition, none under `prefers-reduced-motion`); `:focus-visible` shows a 2px `--accent` outline. Links that set `text-decoration: none` (tag pills, masthead) stay without an underline. Don't reset `text-decoration` on an ordinary link in component CSS — it would cancel the hover. Text selection is `--accent` on `--on-accent` (cream).
- **Validation**: FluentValidation, one validator per input DTO in `JoeBlogs.Application.Validation`; DTOs carry no attributes. Inputs are trimmed once, by the DTO (`PostInputDto.NormalizedTitle`, `CreateTagDto.NormalizedName`); validators and services both read those. Rules outside any rule set are synchronous and cheap (forms run them live via `Components/Forms/FluentValidationValidator`). Rules that query the database go in the `ValidationRuleSets.Database` rule set and run only when a service validates (`IncludeAllRuleSets()`) on save. Writes return `ServiceResult<T>` (`Succeeded` / `Errors` keyed by property / `IsNotFound`); pages pass `Errors` to `PostEditor`/`FluentValidationValidator` via `ServerErrors` to show them inline. Unexpected exceptions are logged and shown as a generic message — never `ex.Message`.
- **DTOs**: Domain models are never exposed directly to the UI; always map through DTOs. Forms bind `CreatePostDto`/`UpdatePostDto`/`CreateTagDto` directly (no separate form models).
- **Nullable reference types**: Enabled project-wide.
- **Time**: Use the injected `TimeProvider` (registered as `TimeProvider.System` by `AddApplication()`); never `DateTime.UtcNow` in services. Tests use `FakeTimeProvider`.
- **Entity Framework**: Repositories accept `IDbContextFactory<BlogDbContext>` and create/dispose a short-lived context per method (Blazor Server concurrency safety). Read-only methods use `.AsNoTracking()`. Saving a post is one repository call (`AddAsync`/`UpdateAsync(post, tagIds)`) that loads the requested tags in a single query (throwing on unknown ids), syncs the join rows and returns the post with tag names loaded — no per-tag lookups or read-back. Deletes use `ExecuteDeleteAsync` and rely on the DB's `ON DELETE CASCADE` for `PostTags`.
- **Rendering modes**: Public pages and both layouts (`MainLayout`, `WideLayout`) are static SSR — do not add `@rendermode` to them. Admin pages use `@rendermode InteractiveServer`. Use `NavigationManager.NotFound()` for 404s.
- **Start-up**: `Program.cs` calls `app.Services.InitialiseDatabaseAsync(seedSampleData: app.Environment.IsDevelopment())`: migrations run in every environment; sample data is seeded only in Development and only into an empty database.
- **Post editor**: `PostEditor` offers Write / Split / Preview (Split by default; the content field spans the full width of a fluid form while other fields keep 760px — `WideLayout` fills the window with 8% side padding, `var(--pad-page)` on mobile), the preview renders as the published post (title, Draft/Published, read time, body, "filed under" tags) and shows `/blog/{slug}` (`EditPost` passes the frozen slug — `PostForEditDto.FrozenSlug` on load, kept out of the form so it never counts as a change; `PostDto.Slug` after a save that froze it — once published, else `IPostService.GetSlugPreviewAsync(title, postId)` — the slug saving would give, clash suffix included — refreshed when the title changes), heading/footnote ids in the preview are prefixed `preview-` so they never clash with the form's ids, the textarea binds on `oninput` (`Program.cs` raises SignalR's `MaximumReceiveMessageSize` to 512 KB so long posts don't drop the circuit), and `PostEditor.razor.js` syncs the preview's scroll to the textarea's while "Sync scroll" is ticked. Cancel and the submit button sit in a sticky save bar pinned to the bottom of the window, which shows "Unsaved changes" (a `role="status"` line) while any field differs from the values the form loaded with (typing an edit back clears it; `PostSaveCoordinator` compares `PostInputDto.Copy()` snapshots by record equality, so a new DTO field is tracked automatically); a failed save's generic error (`role="alert"`) shows in the same bar, so it is on screen wherever save was clicked. On `EditPost` saving keeps the admin on the page: the bar then shows "All changes saved", and the editor counts only the values it submitted as saved (the page calls `SaveAttempt.MarkSaved()` on success), so edits typed while a save awaits the database stay unsaved; `EditPost` hands `UpdatePostAsync` `_model.Copy()` for the same reason (it never mutates the form model itself), and shows the frozen slug as soon as a save reports `PostDto.IsSlugFrozen`. `EditPost` also sets `AutoSave`: a `PeriodicTimer` on the injected `TimeProvider` (interval and policy in `PostSaveCoordinator`) submits a draft's unsaved changes every 5 seconds, but never when the form is invalid, when only those same values already failed (it waits for the next edit), or when the post is published or the publish toggle is ticked — so a half-typed edit never goes live, and publishing, unpublishing and edits to a published post always need an explicit save. A save clicked while an auto-save is in flight runs as soon as it finishes. `NewPost` neither auto-saves nor stays on the page (it creates the post and returns to the list).
- **Markdown headings**: Rendered Markdown sits in a `.jb-prose` container — `.post-body` (post page), `.jb-admin-published-body` (editor preview) and, with `.jb-prose-card` too, the home card's `.jb-body`/`.jb-excerpt`. `app.css` holds the one heading scale as `--prose-h1`…`--prose-h6` (post 26/22/19/17.5/16.5/15.5px, 23/20.5/18.5px for h1–h3 on mobile; cards override h1–h3 to 21/19.5/18.5px and share h4–h6), so each of h1–h6 is at least 5% smaller than the level above and stays below the post title (34px, 26px mobile) or card title (22px). `#` still renders as `<h1>`. Do not add heading rules to component CSS; change the variables. `Infrastructure/HeadingScale` in the E2E tests checks the computed h1–h6 sizes. Images and `<video>` in `.jb-prose` are capped at `max-width: 100%` with `height: auto`, so a wide image (e.g. a 1691px SVG) shrinks to the column on every screen; `Infrastructure/WideImage` checks it on the post page, home card and editor preview.
- **Scoped CSS and child components**: An element rendered by another component (e.g. the `<form>` that `EditForm` renders) carries no scope attribute, so a plain scoped selector never matches it. The same goes for classes passed to `InputText`/`InputTextArea`/`ValidationMessage`. Style them through `::deep` from a wrapper element in your own markup (as `PostEditor` does: `.jb-admin-editor ::deep .jb-admin-form`, `.jb-admin-input`, `.jb-admin-validation`, …).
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
- **Mocking**: Moq (repositories in Application.Tests; `IPostService`/`ITagService` in Web.Tests)
- **Assertions**: FluentAssertions
- **Component tests**: bUnit (Blazor components in isolation, no browser). Admin page tests derive from `AdminPageTestContext` (mocked services + real validators + a `FakeTimeProvider` `Clock` that drives auto-save).
- **Repository tests**: Written once as abstract contracts (`PostRepositoryContract`, `TagRepositoryContract`) and run against SQLite in-memory and against PostgreSQL 17 via Testcontainers (`[Trait("Category", "Postgres")]`). The Postgres fixture applies the real migrations and `MigrationTests` asserts `HasPendingModelChanges()` is false — add a migration whenever the model changes.
- **Architecture tests**: `JoeBlogs.Architecture.Tests` fails the build if a layer takes a forbidden dependency.
- **E2E tests**: `JoeBlogs.E2E.Tests` drives headless Chromium (Playwright for .NET) against the real `Program.cs` pipeline, hosted on Kestrel by `WebApplicationFactory` (`Infrastructure/BlogAppFactory`) over a Testcontainers PostgreSQL 17 database migrated by the app itself. Each test starts from an empty database and seeds through `IPostService`/`ITagService`; a settable `TestClock` replaces `TimeProvider` so publish days are deterministic. The browser can reach only the app (off-origin requests are aborted). Entra ID is replaced only at its edges, inside the test project: the OIDC handler gets static fake IdP metadata (an anonymous admin request must redirect to it), and a test-only endpoint issues the app's real auth cookie for a chosen email — cookie auth, the `AdminOnly` allow-list and the access-denied redirect are production code. Admin tests wait for a `JS.RenderBatch` over the circuit before interacting: `OpenAdminAsync` for the first page, `WaitForInteractiveAsync` after clicking through to another admin page. Every browser context is traced; traces land in `bin/<config>/net10.0/playwright-traces/` and CI uploads them when the run fails. Tests are tagged `[Trait("Category", "E2E")]`. Keep them to user-visible features that can fail; leave rule permutations to unit tests.
- **Run all tests**: `dotnet test` from solution root (needs Docker running for the Postgres and E2E tests; the E2E fixture downloads Chromium on first run). Without Docker: `dotnet test --filter "Category!=Postgres&Category!=E2E"`. Only E2E: `dotnet test tests/JoeBlogs.E2E.Tests`.
- **CI**: `.github/workflows/tests.yml` runs on every pull request and is called by `deploy.yml`, which runs on every push to `main` (each merged PR) and on manual dispatch (`needs: test`; write permissions are scoped to the deploy job only), so the image is only built and deployed when the whole suite — E2E included — passes. It builds Release, installs Chromium with OS deps via `playwright.ps1 install --with-deps chromium`, then runs the non-E2E and E2E suites as separate steps.
- **Snyk**: `.github/workflows/snyk-security.yml` runs on PRs and pushes to `main` and needs the `SNYK_TOKEN` repository secret. It restores NuGet packages first (Snyk reads `project.assets.json`), then runs Snyk Code (SARIF → GitHub Code Scanning), Open Source, IaC (`infra/`) and Container scans. PRs use `snyk test`; pushes to `main` use `snyk monitor` / `--report`. Findings (exit code 1) are reported but do not fail the job; errors such as a missing/invalid token do.

## Key Dependencies

### Installed

| Package | Version | Project | Purpose |
|---------|---------|---------|----------|
| FluentValidation | 12.2.0 | Application | Input validators |
| FluentValidation.DependencyInjectionExtensions | 12.2.0 | Application | `AddValidatorsFromAssemblyContaining` |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.7 | Application | `AddApplication()` extension |
| Microsoft.EntityFrameworkCore | 10.0.7 | Infrastructure | ORM framework |
| Microsoft.EntityFrameworkCore.Relational | 10.0.7 | Infrastructure | Relational DB support |
| Microsoft.EntityFrameworkCore.Design | 10.0.7 | Infrastructure, Web | EF Core migrations tooling |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.1 | Infrastructure | PostgreSQL provider |
| Markdig | 1.1.3 | Web | Markdown rendering |
| HtmlSanitizer | 11.0.75 | Web | Allow-list sanitising of rendered Markdown |
| Microsoft.Identity.Web | 4.19.0 | Web | Entra ID OIDC + cookie auth |
| Microsoft.Identity.Web.UI | 4.19.0 | Web | Sign-in / sign-out controllers |
| Microsoft.AspNetCore.DataProtection | 10.0.7 | Web | Explicit pin to patch GHSA-9mv3-2cwr-p262 (transitive 10.0.0 from Identity.Web was vulnerable) |
| Microsoft.AspNetCore.DataProtection.Abstractions | 10.0.7 | Web | Same — paired with the override above |
| System.Security.Cryptography.Pkcs | 10.0.15 | Web | Explicit pin to patch GHSA-846f-f764-76mx / GHSA-2fmv-rv2c-59x7 (transitive 10.0.6) |
| Microsoft.Bcl.Cryptography | 10.0.16 | Web | Explicit pin to patch GHSA-jhxf-6qff-p2jg (transitive 10.0.2 from Identity.Web 4.19.0) |
| xunit | 2.9.3 | All test projects | Test framework |
| coverlet.collector | 6.0.4 | All test projects | Code coverage |
| FluentAssertions | 8.9.0 | Domain.Tests, Application.Tests, Infrastructure.Tests, Architecture.Tests, E2E.Tests | Readable assertions |
| FluentAssertions | 8.3.0 | Web.Tests | Readable assertions |
| Moq | 4.20.72 | Application.Tests, Web.Tests | Mocking interfaces |
| Microsoft.Extensions.TimeProvider.Testing | 10.11.1 | Application.Tests, Web.Tests | `FakeTimeProvider` (Web.Tests: drives the editor's auto-save timer) |
| Microsoft.Extensions.DependencyInjection | 10.0.7 | Application.Tests | Building a provider to test `AddApplication()` |
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.7 | Infrastructure.Tests | In-memory SQLite for integration tests |
| SQLitePCLRaw.lib.e_sqlite3 | 2.1.14 | Infrastructure.Tests | Pin to patch GHSA-2m69-gcr7-jv3q (transitive 2.1.11) |
| Testcontainers.PostgreSql | 4.17.0 | Infrastructure.Tests, E2E.Tests | Throwaway PostgreSQL for repository/migration and E2E tests |
| bunit | 2.15.2 | Web.Tests | Blazor component testing |
| NetArchTest.Rules | 1.3.2 | Architecture.Tests | Layer-dependency rules |
| System.Security.Cryptography.Xml | 10.0.15 | Web.Tests, Architecture.Tests, E2E.Tests | Pin to patch transitive 10.0.6 advisories |
| Microsoft.Playwright | 1.65.2 | E2E.Tests | Headless Chromium browser automation |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.7 | E2E.Tests | `WebApplicationFactory` hosting the real app on Kestrel |

