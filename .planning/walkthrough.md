# JoeBlogs — Phase 0–3 & DbContext Factory Migration Walkthrough

A linear, step-by-step walkthrough of every change made during project scaffolding (Phase 0), core domain implementation (Phase 1), infrastructure / data layer implementation (Phase 2), public blog UI (Phase 3), and the DbContext factory migration for Blazor Server concurrency safety.

---

## Phase 0: Project Scaffolding

### 1. Solution & Projects

Created a .NET 10 solution with Clean Architecture — three source projects and three test projects.

```
dotnet new sln -n JoeBlogs
dotnet new classlib -n JoeBlogs.Core -o src/JoeBlogs.Core --framework net10.0
dotnet new classlib -n JoeBlogs.Infrastructure -o src/JoeBlogs.Infrastructure --framework net10.0
dotnet new blazor -n JoeBlogs.Web -o src/JoeBlogs.Web --framework net10.0 --interactivity Server --empty
dotnet new xunit -n JoeBlogs.Core.Tests -o tests/JoeBlogs.Core.Tests --framework net10.0
dotnet new xunit -n JoeBlogs.Infrastructure.Tests -o tests/JoeBlogs.Infrastructure.Tests --framework net10.0
dotnet new xunit -n JoeBlogs.Web.Tests -o tests/JoeBlogs.Web.Tests --framework net10.0
```

All six projects were added to the solution:

```
dotnet sln add src/JoeBlogs.Core/JoeBlogs.Core.csproj
dotnet sln add src/JoeBlogs.Infrastructure/JoeBlogs.Infrastructure.csproj
dotnet sln add src/JoeBlogs.Web/JoeBlogs.Web.csproj
dotnet sln add tests/JoeBlogs.Core.Tests/JoeBlogs.Core.Tests.csproj
dotnet sln add tests/JoeBlogs.Infrastructure.Tests/JoeBlogs.Infrastructure.Tests.csproj
dotnet sln add tests/JoeBlogs.Web.Tests/JoeBlogs.Web.Tests.csproj
```

### 2. Project References (Clean Architecture)

The dependency graph enforces Clean Architecture — Core has no project references, Infrastructure depends on Core, and Web depends on both:

```
JoeBlogs.Infrastructure → JoeBlogs.Core
JoeBlogs.Web            → JoeBlogs.Core
JoeBlogs.Web            → JoeBlogs.Infrastructure
```

Test projects reference the layer they test:

```
JoeBlogs.Core.Tests            → JoeBlogs.Core
JoeBlogs.Infrastructure.Tests  → JoeBlogs.Infrastructure, JoeBlogs.Core
JoeBlogs.Web.Tests             → JoeBlogs.Web
```

### 3. NuGet Packages

Added testing libraries to `JoeBlogs.Core.Tests`:

| Package           | Version | Purpose               |
|-------------------|---------|-----------------------|
| Moq               | 4.20.72 | Mocking interfaces    |
| FluentAssertions  | 8.9.0   | Readable assertions   |

### 4. InternalsVisibleTo

Added to `src/JoeBlogs.Core/JoeBlogs.Core.csproj` so tests can access `internal` methods (like `GenerateSlug`):

```xml
<ItemGroup>
  <InternalsVisibleTo Include="JoeBlogs.Core.Tests" />
</ItemGroup>
```

### 5. Cleanup

Removed all template placeholder files: `Class1.cs` from class libraries and `UnitTest1.cs` from test projects.

### 6. AGENTS.md

Created at repo root. Documents the project's architecture, conventions, solution structure, testing strategy, and key dependencies. This file is intended to be updated with every significant change as a guide for AI agents and developers.

### 7. README.md

Created at repo root. Includes:
- Project description
- AI-generated code disclaimer
- Getting started instructions
- Architecture summary

---

## Phase 1: Core Domain (TDD)

### 8. Domain Models — `src/JoeBlogs.Core/Models/`

Three models define the data domain:

**`Post.cs`** — The central entity. A blog post with title, URL slug, Markdown content, summary, publication state, and timestamps.

```csharp
public class Post
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string Slug { get; set; }          // URL-friendly identifier
    public string Content { get; set; }       // Markdown content
    public string Summary { get; set; }
    public bool IsPublished { get; set; }
    public DateTime? PublishedAt { get; set; } // null for drafts
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ICollection<PostTag> PostTags { get; set; }
}
```

**`Tag.cs`** — A category/label for posts. Has its own slug for URL filtering.

```csharp
public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Slug { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<PostTag> PostTags { get; set; }
}
```

**`PostTag.cs`** — Join entity for the many-to-many relationship between Posts and Tags.

```csharp
public class PostTag
{
    public int PostId { get; set; }
    public Post Post { get; set; }
    public int TagId { get; set; }
    public Tag Tag { get; set; }
}
```

### 9. Repository Interfaces — `src/JoeBlogs.Core/Interfaces/`

Interfaces define the data access contract. The Core layer owns these; Infrastructure implements them.

**`IPostRepository.cs`** — Full CRUD plus query methods for published posts and tag filtering:

- `GetByIdAsync(int id)` — Single post by primary key
- `GetBySlugAsync(string slug)` — Single post by URL slug (for public pages)
- `GetAllPublishedAsync()` — All published posts (public blog listing)
- `GetPublishedByTagAsync(string tagSlug)` — Published posts filtered by tag
- `GetAllAsync()` — All posts including drafts (admin listing)
- `AddAsync(Post post)` — Create
- `UpdateAsync(Post post)` — Update
- `DeleteAsync(Post post)` — Delete

**`ITagRepository.cs`** — CRUD for tags plus lookup by name (for duplicate detection):

- `GetByIdAsync(int id)`
- `GetBySlugAsync(string slug)`
- `GetByNameAsync(string name)` — Used by TagService to prevent duplicate names
- `GetAllAsync()`
- `AddAsync(Tag tag)`, `UpdateAsync(Tag tag)`, `DeleteAsync(Tag tag)`

**`IUnitOfWork.cs`** — Single method `SaveChangesAsync()` to commit changes across repositories in one transaction.

### 10. DTOs — `src/JoeBlogs.Core/DTOs/`

DTOs decouple the domain models from the UI. Domain models are never exposed directly.

| DTO              | Purpose                                      |
|------------------|----------------------------------------------|
| `PostDto`        | Full post data (for single post view/edit)   |
| `PostSummaryDto` | Lightweight post (for list views — no Content) |
| `TagDto`         | Tag display (id, name, slug)                 |
| `CreatePostDto`  | Input for creating a post (with validation)  |
| `UpdatePostDto`  | Input for updating a post (includes Id)      |
| `CreateTagDto`   | Input for creating a tag (with validation)   |

`CreatePostDto` and `UpdatePostDto` include `DataAnnotations` validation (`[Required]`, `[StringLength]`) and accept `List<int> TagIds` for tag association.

### 11. PostService — `src/JoeBlogs.Core/Services/PostService.cs`

The PostService orchestrates all post operations. It depends on `IPostRepository`, `ITagRepository`, and `IUnitOfWork` (injected via constructor).

**Methods:**

| Method | Behaviour |
|--------|-----------|
| `GetPublishedPostsAsync()` | Returns published posts as `PostSummaryDto` list |
| `GetPublishedPostsByTagAsync(tagSlug)` | Returns published posts filtered by tag slug |
| `GetPostBySlugAsync(slug)` | Returns full `PostDto` or null |
| `GetPostByIdAsync(id)` | Returns full `PostDto` or null |
| `GetAllPostsAsync()` | Returns all posts (admin — includes drafts) |
| `CreatePostAsync(dto)` | Creates post, generates slug, associates tags, sets timestamps. If `IsPublished`, sets `PublishedAt` to now |
| `UpdatePostAsync(dto)` | Updates post fields, regenerates slug from new title, reassociates tags. If newly published (was draft → now published), sets `PublishedAt` |
| `DeletePostAsync(id)` | Deletes post by id. Returns `true` if found, `false` if not |

**Slug generation** — Delegated to the shared `Slug` helper class (see section 11a below). PostService calls `Slug.GenerateSlug()` for both creation and updates.

**Mapping** — Private static methods `MapToDto` and `MapToSummaryDto` convert domain models to DTOs, including nested tag mapping from `PostTags` navigation property.

### 11a. Slug Helper — `src/JoeBlogs.Core/Services/Helpers/Slug.cs`

Slug generation was extracted from PostService into a shared `Slug` helper class so both PostService and TagService can reuse it.

```csharp
public class Slug
{
    internal static string GenerateSlug(string title)
    {
        // 1. Lowercase the title
        // 2. Remove all non-alphanumeric, non-space, non-hyphen characters
        // 3. Replace whitespace runs with single hyphens
        // 4. Collapse consecutive hyphens
        // 5. Trim leading/trailing hyphens
    }
}
```

Examples: `"My First Blog Post!"` → `"my-first-blog-post"`, `"C# Tips & Tricks"` → `"c-tips-tricks"`

The method is `internal static` — accessible to tests via `InternalsVisibleTo`.

### 12. TagService — `src/JoeBlogs.Core/Services/TagService.cs`

The TagService handles tag operations. Depends on `ITagRepository` and `IUnitOfWork`.

**Methods:**

| Method | Behaviour |
|--------|-----------|
| `GetAllTagsAsync()` | Returns all tags as `TagDto` list |
| `GetTagByIdAsync(id)` | Returns `TagDto` or null |
| `GetTagBySlugAsync(slug)` | Returns `TagDto` or null |
| `CreateTagAsync(dto)` | Checks for duplicate name via `GetByNameAsync` — throws `InvalidOperationException` if exists. Creates tag with generated slug |
| `DeleteTagAsync(id)` | Deletes tag by id. Returns `true`/`false` |

Uses the shared `Slug.GenerateSlug()` helper for slug generation.

### 13. Unit Tests — `tests/JoeBlogs.Core.Tests/Services/`

All 42 tests follow the Arrange/Act/Assert pattern using Moq for repository mocking and FluentAssertions for readable assertions.

**`PostServiceTests.cs`** — 26 tests across 9 groups:

| Group | Tests | What's verified |
|-------|-------|-----------------|
| `GetPublishedPostsAsync` | 3 | Returns published posts, empty list, tag mapping |
| `GetPublishedPostsByTagAsync` | 1 | Delegates tag filtering to repository |
| `GetPostBySlugAsync` | 2 | Returns post when found, null when not |
| `GetPostByIdAsync` | 2 | Returns post when found, null when not |
| `GetAllPostsAsync` | 1 | Returns all posts including drafts |
| `CreatePostAsync` | 5 | Slug generation, PublishedAt logic, tag association, invalid tag handling, SaveChanges called |
| `UpdatePostAsync` | 4 | Updates fields/slug, null when not found, PublishedAt on newly published, tag reassociation |
| `DeletePostAsync` | 2 | True when found (verifies DeleteAsync called), false when not found |
| `GenerateSlug` | 6 | Theory with 6 input/expected pairs (calls `Slug.GenerateSlug`) |

**`TagServiceTests.cs`** — 16 tests across 6 groups:

| Group | Tests | What's verified |
|-------|-------|-----------------|
| `GetAllTagsAsync` | 2 | Returns all tags, empty list |
| `GetTagByIdAsync` | 2 | Returns tag when found, null when not |
| `GetTagBySlugAsync` | 2 | Returns tag when found, null when not |
| `CreateTagAsync` | 3 | Slug generation, duplicate name throws `InvalidOperationException`, SaveChanges called |
| `DeleteTagAsync` | 2 | True when found, false when not |
| `GenerateSlug` | 5 | Theory with 5 input/expected pairs (calls `Slug.GenerateSlug`) |

---

## Phase 2: Infrastructure / Data Layer (TDD)

### 14. BlogDbContext — `src/JoeBlogs.Infrastructure/Data/BlogDbContext.cs`

The EF Core `DbContext` maps domain models to PostgreSQL. It exposes three `DbSet` properties and configures entity rules in `OnModelCreating`:

```csharp
public class BlogDbContext : DbContext
{
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<PostTag> PostTags => Set<PostTag>();
}
```

**Entity configurations:**

| Entity | Configuration |
|--------|---------------|
| Post | `Title` required, max 200 chars; `Slug` required, max 200 chars, unique index; `Content` required; `Summary` max 500 chars |
| Tag | `Name` required, max 50 chars, unique index; `Slug` required, max 100 chars, unique index |
| PostTag | Composite primary key `(PostId, TagId)`; cascade delete on both `Post` and `Tag` foreign keys |

### 15. PostRepository — `src/JoeBlogs.Infrastructure/Repositories/PostRepository.cs`

Implements `IPostRepository` using `IDbContextFactory<BlogDbContext>`. Each method creates and disposes its own `BlogDbContext` via the factory, following Microsoft's guidance for Blazor Server concurrency safety. All read-only query methods use `.AsNoTracking()` and include eager loading of `PostTags` → `Tag` via `Include`/`ThenInclude`. Write methods create a context, perform the operation, and call `SaveChangesAsync()` before disposing.

| Method | Behaviour |
|--------|-----------|
| `GetByIdAsync(id)` | Returns post with tags or null |
| `GetBySlugAsync(slug)` | Returns post with tags or null |
| `GetAllPublishedAsync()` | Published posts, ordered by `PublishedAt` descending, with tags |
| `GetPublishedByTagAsync(tagSlug)` | Published posts filtered by tag slug, ordered by `PublishedAt` descending |
| `GetAllAsync()` | All posts (including drafts), ordered by `CreatedAt` descending, with tags |
| `AddAsync(post)` | Creates context, adds and saves post |
| `UpdateAsync(post)` | Creates context, updates and saves post |
| `DeleteAsync(post)` | Creates context, removes and saves post |

### 16. TagRepository — `src/JoeBlogs.Infrastructure/Repositories/TagRepository.cs`

Implements `ITagRepository` using `IDbContextFactory<BlogDbContext>`. Like `PostRepository`, each method creates and disposes its own context. All read-only query methods use `.AsNoTracking()` and include `PostTags` navigation property. Write methods create a context, perform the operation, and call `SaveChangesAsync()` before disposing.

| Method | Behaviour |
|--------|-----------|
| `GetByIdAsync(id)` | Returns tag with PostTags or null |
| `GetBySlugAsync(slug)` | Returns tag with PostTags or null |
| `GetByNameAsync(name)` | Returns tag with PostTags or null (for duplicate detection) |
| `GetAllAsync()` | All tags ordered by `Name` ascending, with PostTags |
| `AddAsync(tag)` | Creates context, adds and saves tag |
| `UpdateAsync(tag)` | Creates context, updates and saves tag |
| `DeleteAsync(tag)` | Creates context, removes and saves tag |

### 17. UnitOfWork — `src/JoeBlogs.Infrastructure/UnitOfWork.cs`

Implements `IUnitOfWork` using `IDbContextFactory<BlogDbContext>`. Repositories now handle their own context lifecycle and `SaveChangesAsync()`, so this is kept for backward compatibility with service code:

```csharp
public class UnitOfWork : IUnitOfWork
{
    private readonly IDbContextFactory<BlogDbContext> _factory;

    public UnitOfWork(IDbContextFactory<BlogDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<int> SaveChangesAsync()
    {
        using var context = _factory.CreateDbContext();
        return await context.SaveChangesAsync();
    }
}
```

### 18. DatabaseSeeder — `src/JoeBlogs.Infrastructure/Data/DatabaseSeeder.cs`

Seeds development data when the database is empty (checks `Posts.AnyAsync()` first to avoid duplicates):

- **4 Tags**: C#, Blazor, .NET, EF Core
- **3 Posts**: 2 published (backdated), 1 draft
- **Tag associations**: Post 1 → Blazor, C#, .NET; Post 2 → EF Core, C#, .NET; Post 3 → .NET

### 19. EF Core Migrations — `src/JoeBlogs.Infrastructure/Data/Migrations/`

Initial migration generated for PostgreSQL using `dotnet ef migrations add`. Applied automatically in development mode via `MigrateAsync()` in `Program.cs`.

### 20. NuGet Packages — Infrastructure & Tests

**`JoeBlogs.Infrastructure.csproj`:**

| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.EntityFrameworkCore | 10.0.7 | ORM framework |
| Microsoft.EntityFrameworkCore.Relational | 10.0.7 | Relational DB support |
| Microsoft.EntityFrameworkCore.Design | 10.0.7 | EF Core migrations tooling |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.1 | PostgreSQL provider |

**`JoeBlogs.Web.csproj`:**

| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.EntityFrameworkCore.Design | 10.0.7 | EF Core migrations tooling |

**`JoeBlogs.Infrastructure.Tests.csproj`:**

| Package | Version | Purpose |
|---------|---------|---------|
| FluentAssertions | 8.9.0 | Readable test assertions |
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.7 | In-memory SQLite for integration tests |

### 21. DI Registration — `src/JoeBlogs.Web/Program.cs`

`Program.cs` was updated to wire up all Infrastructure and Core services:

```csharp
// Database — factory pattern for Blazor Server concurrency safety
builder.Services.AddDbContextFactory<BlogDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("BlogDb")));

// Repositories
builder.Services.AddScoped<IPostRepository, PostRepository>();
builder.Services.AddScoped<ITagRepository, TagRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Services
builder.Services.AddScoped<PostService>();
builder.Services.AddScoped<TagService>();
```

In development mode, the app automatically applies pending migrations and seeds data:

```csharp
if (app.Environment.IsDevelopment())
{
    var factory = app.Services.GetRequiredService<IDbContextFactory<BlogDbContext>>();
    using var db = factory.CreateDbContext();
    await db.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(db);
}
```

### 22. Configuration — `appsettings.json` / `appsettings.Development.json`

Both files now include the `ConnectionStrings` structure with an empty `BlogDb` value (actual connection string comes from User Secrets or environment variables — never committed):

```json
{
  "ConnectionStrings": {
    "BlogDb": ""
  }
}
```

### 23. Dockerfile

Multi-stage build targeting the Blazor Web App:

1. **Build stage** (`mcr.microsoft.com/dotnet/sdk:10.0`) — copies solution and project files for layer caching, restores dependencies, publishes the Web project for `linux-x64`
2. **Runtime stage** (`mcr.microsoft.com/dotnet/aspnet:10.0`) — copies published output, exposes port 8080, runs `JoeBlogs.Web.dll`

### 24. Docker Compose — `docker-compose.yml`

Two services for local development:

| Service | Image | Purpose |
|---------|-------|---------|
| `db` | `postgres:17` | PostgreSQL database with health check and persistent volume |
| `app` | Built from `Dockerfile` | Blazor Web App, depends on `db` (waits for health check) |

The `app` service injects the connection string via environment variable (`ConnectionStrings__BlogDb`). All credentials come from `.env` (gitignored) — a `.env.example` with placeholder values is tracked for developer reference.

Run with:

```bash
cp .env.example .env   # fill in your values
docker compose up --build
```

App is available at `http://localhost:5001`.

### 25. Integration Tests — `tests/JoeBlogs.Infrastructure.Tests/`

All 44 tests use in-memory SQLite (via `Microsoft.EntityFrameworkCore.Sqlite`) and FluentAssertions. A shared `SqliteDbContextFactory` helper implements `IDbContextFactory<BlogDbContext>` using an in-memory SQLite connection, enabling repository and UnitOfWork tests to use the same factory pattern as production code. Each test class creates its own factory instance for isolation.

**`Data/BlogDbContextTests.cs`** — 14 tests:

| Area | Tests | What's verified |
|------|-------|-----------------|
| DbSet properties | 3 | Posts, Tags, and PostTags DbSets exist |
| Post constraints | 3 | Title required, Slug required, Slug unique |
| Tag constraints | 3 | Name required, Name unique, Slug unique |
| PostTag config | 1 | Composite primary key (PostId, TagId) |
| Navigation | 1 | Post navigates to Tags through PostTags |
| Cascade delete | 1 | Deleting a Post cascades to PostTags |
| Max lengths | 2 | Post Title max 200, Tag Name max 50 |

**`Data/UnitOfWorkTests.cs`** — 2 tests:

| Tests | What's verified |
|-------|-----------------|
| `SaveChangesAsync_Should_Persist_Changes` | Changes are committed to database |
| `SaveChangesAsync_Should_Return_Zero_When_No_Changes` | Returns 0 when nothing changed |

**`Repositories/PostRepositoryTests.cs`** — 15 tests:

| Group | Tests | What's verified |
|-------|-------|-----------------|
| `GetByIdAsync` | 3 | Returns post when found, null when not, includes tags |
| `GetBySlugAsync` | 3 | Returns post when found, null when not, includes tags |
| `GetAllPublishedAsync` | 3 | Only published posts, ordered by PublishedAt desc, includes tags |
| `GetPublishedByTagAsync` | 1 | Filters published posts by tag slug |
| `GetAllAsync` | 2 | Returns all posts, ordered by CreatedAt desc |
| `AddAsync` / `UpdateAsync` / `DeleteAsync` | 3 | CRUD operations persist correctly |

**`Repositories/TagRepositoryTests.cs`** — 12 tests:

| Group | Tests | What's verified |
|-------|-------|-----------------|
| `GetByIdAsync` | 2 | Returns tag when found, null when not |
| `GetBySlugAsync` | 2 | Returns tag when found, null when not |
| `GetByNameAsync` | 2 | Returns tag when found, null when not |
| `GetAllAsync` | 3 | Returns all tags, ordered by Name, empty when none |
| `AddAsync` / `UpdateAsync` / `DeleteAsync` | 3 | CRUD operations persist correctly |

---

## Phase 3: Public Blog UI

### 26. Domain Model — PostType

Added `PostType` enum to `src/JoeBlogs.Core/Models/PostType.cs`:

```csharp
public enum PostType
{
    Long,
    Short
}
```

Updated `Post.cs` with a `PostType` property defaulting to `Long`:

```csharp
public PostType PostType { get; set; } = PostType.Long;
```

PostType distinguishes between long-form articles (title, excerpt, read-more link) and short-form notes (body only, no title in timeline view).

### 27. DTO Updates

Updated DTOs to support PostType, computed read time, and tag post counts:

| DTO | Changes |
|-----|---------|
| `PostDto` | Added `PostType` and `ReadTimeMinutes` properties |
| `PostSummaryDto` | Added `PostType` and `ReadTimeMinutes` properties |
| `CreatePostDto` | Added `PostType` property (defaults to `Long`) |
| `UpdatePostDto` | Added `PostType` property (defaults to `Long`) |
| `TagDto` | Added `PostCount` property |

`ReadTimeMinutes` is computed by `PostService.CalculateReadTime()` at 200 words per minute.

### 28. Repository & Service Updates

**`ITagRepository`** — Added `GetAllWithPublishedPostCountAsync()` returning `IReadOnlyList<(Tag Tag, int PublishedPostCount)>` for the tag cloud component.

**`TagRepository`** — Implemented the new method: counts published posts per tag, ordered by count descending then name ascending.

**`TagService`** — Added `GetAllTagsWithCountsAsync()` which calls the new repository method and maps results to `TagDto` with `PostCount` populated.

### 29. Database & Seeder Updates

**AddPostType migration** — Added `PostType` string column to the `Posts` table with a default value of `"Long"`.

**DatabaseSeeder** — Expanded seed data from 4 tags + 3 posts to **8 tags + 9 posts**:
- **8 Tags**: C#, Blazor, .NET, EF Core, Writing, Tools, Notes, Side Project
- **9 Posts**: 4 long-form articles + 4 short-form notes (8 published) + 1 long-form draft
- Meaningful tag associations across all posts

### 30. Markdig — `src/JoeBlogs.Web/JoeBlogs.Web.csproj`

Added the Markdig NuGet package for Markdown-to-HTML rendering:

| Package | Version | Purpose |
|---------|---------|---------|
| Markdig | 1.1.3 | Markdown rendering with advanced extensions |

### 31. Blog Components — `src/JoeBlogs.Web/Components/Blog/`

Three reusable components for displaying blog content:

**`TagPill.razor`** — Renders a single tag as a clickable pill-shaped link navigating to `/tag/{slug}`.

**`TagCloud.razor`** — Displays all tags with frequency-based font sizing (fewer posts = smaller, more posts = larger) and post count badges.

**`PostCard.razor`** — Renders a blog post in timeline format with title, excerpt (for long posts), read time, publication date, and tag pills.

Each component has an accompanying `.razor.css` file for scoped styling.

### 32. Layout Components — `src/JoeBlogs.Web/Components/Layout/`

**`MainLayout.razor`** — Master layout rewritten from template. Composes SiteHeader (static), a two-column grid with main content area and Sidebar (interactive server), SiteFooter (interactive), and Blazor error UI. On mobile (≤768px), the grid collapses to a single column with reduced gap, and the sidebar is fully hidden via `display: none`.

**`SiteHeader.razor`** — ASCII masthead logo with two variants: a full-width desktop version (`.jb-mast-desktop`) and a compact "Joe's blog" mobile version (`.jb-mast-mobile`). The subheading includes navigation links (about, contact, tags, and a mobile-only GitHub link via `.jb-mobile-only`) and on mobile (≤768px) the subhead links wrap to a separate line via `.jb-subhead-links`. The desktop masthead hides and the compact variant displays on mobile.

**`SiteFooter.razor`** — Footer with copyright, RSS/contact links, and a back-to-top button (uses `IJSRuntime` for smooth scroll). On mobile (≤768px), padding reduces from `20px 0 32px` to `16px 0 24px`.

**`Sidebar.razor`** — Interactive sidebar with about section, TagCloud component, and external links (github, email) in the "elsewhere" section. Injects `TagService` to load tags with post counts. On mobile (≤768px), the entire sidebar is hidden (`display: none`) since key navigation links (about, contact, tags, github) are available via the header subhead.

**`ReconnectModal.razor`** — Custom Blazor reconnection dialog for handling server connection loss with retry logic and session state feedback.

All layout components have accompanying `.razor.css` files for scoped styling.

### 33. Pages — `src/JoeBlogs.Web/Components/Pages/`

**`Home.razor`** (`/`) — Rewritten from template. Displays all published posts grouped by date in reverse chronological order, each rendered via PostCard. Injects `PostService`.

**`BlogPost.razor`** (`/blog/{Slug}`) — Individual blog post page. Renders Markdown content to HTML using Markdig with advanced extensions. Shows publication metadata, tag pills, and bidirectional navigation links (older/newer posts). Redirects to `/not-found` for missing or unpublished posts. Injects `PostService` and `NavigationManager`. On mobile (≤768px), the post title shrinks from 34px to 26px, and the prev/next navigation collapses from a two-column grid to a single column.

**`TagPage.razor`** (`/tag/{Slug}`) — Tag archive page showing all posts with a specific tag, grouped by date. Displays tag name and post count. Shows empty state with TagCloud fallback when no posts match. Injects `PostService` and `TagService`.

**`Tags.razor`** (`/tags`) — Full-page tag cloud displaying all tags with frequency-based sizing. Uses the existing `TagCloud` component in a larger format with increased gap and font size. Injects `TagService`.

**`NotFound.razor`** (`/not-found`) — Restyled custom 404 error page with heading and back-to-home link.

**`Error.razor`** (`/Error`) — Restyled application error page with generic error message and optional request ID for diagnostics.

### 34. Global Imports — `src/JoeBlogs.Web/Components/_Imports.razor`

Updated to include the `JoeBlogs.Web.Components.Blog` namespace so Blog components are available throughout the component tree without per-file `@using` directives.

### 35. Static Assets — `src/JoeBlogs.Web/wwwroot/app.css`

Global design system stylesheet with:
- Warm beige/cream/brown colour palette using OKLCH colour space
- CSS custom properties for paper colours, ink shades, link colours, tag pill styling
- Typography system using IBM Plex Serif (body) and IBM Plex Mono (meta/code/masthead)
- Spacing and sizing system
- CSS reset and base styles
- Blazor error boundary and form validation styles
- Mobile-responsive overrides at 768px breakpoint: `--pad-page` reduces from 56px to 20px, `--gap-day` reduces from 48px to 32px

### 36. App Shell — `src/JoeBlogs.Web/Components/App.razor`

HTML5 document shell with preconnected Google Fonts (IBM Plex Mono + Serif), asset-based stylesheet loading, ResourcePreloader, ImportMap, Routes component, ReconnectModal, and Blazor framework script.

### 37. bUnit Component Tests — `tests/JoeBlogs.Web.Tests/`

Added bUnit and supporting packages to the Web.Tests project:

| Package | Version | Purpose |
|---------|---------|---------|
| bunit | 2.0.33-preview | Blazor component testing |
| FluentAssertions | 8.3.0 | Readable test assertions |
| Moq | 4.20.72 | Mocking interfaces |

**`Components/PostCardTests.cs`** — 7 tests:

| Tests | What's verified |
|-------|-----------------|
| 7 | Long post title/excerpt/read-more/read-time rendering, short post body-only rendering, tag rendering, post type CSS classes |

**`Components/TagCloudTests.cs`** — 5 tests:

| Tests | What's verified |
|-------|-----------------|
| 5 | Tag count rendering, tag links to `/tag/{slug}`, post count badges, frequency-based font sizing (0.85em–1.25em scale), uniform sizing for equal counts |

**`Components/TagPillTests.cs`** — 2 tests:

| Tests | What's verified |
|-------|-----------------|
| 2 | Tag link href and text content, CSS class application |

---

## Post-Phase 3: DbContext Factory Migration

Migrated from scoped `DbContext` injection to `IDbContextFactory<BlogDbContext>` for Blazor Server concurrency safety, per [Microsoft's guidance](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/#using-a-dbcontext-factory-eg-for-blazor).

### 38. SqliteDbContextFactory — `tests/JoeBlogs.Infrastructure.Tests/SqliteDbContextFactory.cs`

Replaced inline `DbContextOptions` setup in each test class with a shared factory that implements `IDbContextFactory<BlogDbContext>`:

```csharp
public class SqliteDbContextFactory : IDbContextFactory<BlogDbContext>, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<BlogDbContext> _options;

    public SqliteDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<BlogDbContext>()
            .UseSqlite(_connection)
            .Options;
        using var context = new BlogDbContext(_options);
        context.Database.EnsureCreated();
    }

    public BlogDbContext CreateDbContext() => new(_options);
    public void Dispose() => _connection.Dispose();
}
```

All infrastructure test classes (`PostRepositoryTests`, `TagRepositoryTests`, `UnitOfWorkTests`, `BlogDbContextTests`) now use this factory, mirroring the production DI pattern.

### 39. Repository & UnitOfWork Refactor

| Component | Before | After |
|-----------|--------|-------|
| `PostRepository` | Constructor-injected `BlogDbContext` | Constructor-injected `IDbContextFactory<BlogDbContext>`; creates/disposes context per method |
| `TagRepository` | Constructor-injected `BlogDbContext` | Constructor-injected `IDbContextFactory<BlogDbContext>`; creates/disposes context per method |
| `UnitOfWork` | Constructor-injected `BlogDbContext` | Constructor-injected `IDbContextFactory<BlogDbContext>`; creates context in `SaveChangesAsync()` |
| `Program.cs` | `AddDbContext<BlogDbContext>` | `AddDbContextFactory<BlogDbContext>` |
| Auto-migration | `CreateScope()` → resolve `BlogDbContext` | Resolve `IDbContextFactory` → `CreateDbContext()` |

### 40. PostService Adjustments

`PostService.CreatePostAsync()` and `UpdatePostAsync()` now use FK-only `PostTag` objects (setting `TagId` only, not the full `Tag` navigation property) and re-fetch the post after writes to get fully-loaded navigation properties from a fresh context.

---

## Final State

```
JoeBlogs/
├── AGENTS.md
├── README.md
├── Dockerfile
├── docker-compose.yml
├── .env.example
├── JoeBlogs.slnx
├── src/
│   ├── JoeBlogs.Core/
│   │   ├── Models/          Post.cs, Tag.cs, PostType.cs, PostTag.cs
│   │   ├── Interfaces/      IPostRepository.cs, ITagRepository.cs, IUnitOfWork.cs
│   │   ├── DTOs/            PostDto.cs, PostSummaryDto.cs, TagDto.cs,
│   │   │                    CreatePostDto.cs, UpdatePostDto.cs, CreateTagDto.cs
│   │   └── Services/        PostService.cs, TagService.cs
│   │       └── Helpers/     Slug.cs (shared slug generation)
│   ├── JoeBlogs.Infrastructure/
│   │   ├── Data/
│   │   │   ├── BlogDbContext.cs       EF Core DbContext with entity configurations
│   │   │   ├── DatabaseSeeder.cs      Seeds 8 tags + 9 posts for development
│   │   │   └── Migrations/            EF Core migrations (InitialCreate + AddPostType)
│   │   ├── Repositories/
│   │   │   ├── PostRepository.cs      IPostRepository (eager loading, ordering, tag filtering)
│   │   │   └── TagRepository.cs       ITagRepository (name-ordered listing)
│   │   └── UnitOfWork.cs              IUnitOfWork (wraps IDbContextFactory<BlogDbContext>)
│   └── JoeBlogs.Web/
│       ├── Components/
│       │   ├── Blog/               Reusable blog components
│       │   │   ├── PostCard.razor       Post card with excerpt, read time, tags
│       │   │   ├── TagCloud.razor       Tag cloud with frequency-based sizing
│       │   │   └── TagPill.razor        Clickable tag pill link
│       │   ├── Layout/             Layout components
│       │   │   ├── MainLayout.razor     Master layout (2-col grid → 1-col on mobile)
│       │   │   ├── Sidebar.razor        Sidebar with about, tag cloud, elsewhere (hidden on mobile)
│       │   │   ├── SiteHeader.razor     ASCII masthead (desktop + mobile variants)
│       │   │   ├── SiteFooter.razor     Footer with copyright and back-to-top
│       │   │   └── ReconnectModal.razor Blazor reconnection dialog
│       │   ├── Pages/              Routable pages
│       │   │   ├── Home.razor           / — Published posts grouped by date
│       │   │   ├── BlogPost.razor       /blog/{Slug} — Markdown-rendered post
│       │   │   ├── TagPage.razor        /tag/{Slug} — Posts filtered by tag
│       │   │   ├── Tags.razor           /tags — Full-page tag cloud
│       │   │   ├── NotFound.razor       /not-found — Custom 404 page
│       │   │   └── Error.razor          /Error — Application error page
│       │   ├── App.razor           HTML document shell
│       │   ├── Routes.razor        Blazor routing
│       │   └── _Imports.razor      Global using directives (includes Blog namespace)
│       ├── wwwroot/               Static assets (app.css design system)
│       ├── Program.cs             DI registration, auto-migration, seeding
│       └── appsettings.json / appsettings.Development.json
├── tests/
│   ├── JoeBlogs.Core.Tests/
│   │   └── Services/        PostServiceTests.cs (26 tests), TagServiceTests.cs (16 tests)
│   ├── JoeBlogs.Infrastructure.Tests/
│   │   ├── SqliteDbContextFactory.cs   IDbContextFactory<BlogDbContext> for integration tests
│   │   ├── Data/            BlogDbContextTests.cs, UnitOfWorkTests.cs
│   │   └── Repositories/    PostRepositoryTests.cs, TagRepositoryTests.cs
│   └── JoeBlogs.Web.Tests/
│       └── Components/      PostCardTests.cs (7 tests), TagCloudTests.cs (5 tests), TagPillTests.cs (2 tests)
├── .github/
│   └── agents/               update-docs.agent.md
└── .planning/
    ├── plan.md
    └── walkthrough.md
```

**Build**: ✅ Succeeds with 0 warnings, 0 errors
**Tests**: ✅ 100 passed (42 Core + 44 Infrastructure + 14 Web), 0 failed
