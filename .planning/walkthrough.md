# JoeBlogs — Phase 0–4a Walkthrough

A linear, step-by-step walkthrough of every change made during project scaffolding (Phase 0), core domain implementation (Phase 1), infrastructure / data layer implementation (Phase 2), public blog UI (Phase 3), the DbContext factory migration for Blazor Server concurrency safety, admin auth scaffolding (Phase 4a), the admin post list with delete (Phase 4b), and the admin post create form (Phase 4c).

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
- One heading scale for rendered Markdown (`.jb-prose`, `.jb-prose-card` for home cards) used by the post page, home cards and the editor preview: each level visibly smaller than the one above, all below the post/card title, tightened on mobile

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
│       ├── Authorization/         Custom authorization plumbing (Phase 4a)
│       │   ├── AdminOptions.cs               Bound from "Admin" config
│       │   ├── EmailAllowListRequirement.cs  IAuthorizationRequirement marker
│       │   └── EmailAllowListHandler.cs      Checks signed-in email vs allow-list
│       ├── Components/
│       │   ├── Blog/               Reusable blog components
│       │   │   ├── PostCard.razor       Post card with excerpt, read time, tags
│       │   │   ├── TagCloud.razor       Tag cloud with frequency-based sizing
│       │   │   └── TagPill.razor        Clickable tag pill link
│       │   ├── Layout/             Layout components
│       │   │   ├── MainLayout.razor     Master layout (2-col grid → 1-col on mobile)
│       │   │   ├── Sidebar.razor        Sidebar with about, tag cloud, elsewhere (hidden on mobile)
│       │   │   ├── SiteHeader.razor     ASCII masthead (desktop + mobile variants) + LoginDisplay
│       │   │   ├── SiteFooter.razor     Footer with copyright and back-to-top
│       │   │   ├── LoginDisplay.razor   Sign in / sign out link driven by AuthenticationState (Phase 4a)
│       │   │   └── ReconnectModal.razor Blazor reconnection dialog
│       │   ├── Pages/              Routable pages
│       │   │   ├── Home.razor           / — Published posts grouped by date
│       │   │   ├── BlogPost.razor       /blog/{Slug} — Markdown-rendered post
│       │   │   ├── TagPage.razor        /tag/{Slug} — Posts filtered by tag
│       │   │   ├── Tags.razor           /tags — Full-page tag cloud
│       │   │   ├── NotFound.razor       /not-found — Custom 404 page
│       │   │   ├── Error.razor          /Error — Application error page
│       │   │   └── Admin/               Admin-only pages (Phase 4a + 4b)
│       │   │       ├── Dashboard.razor      /admin/dashboard — landing page with admin nav (AdminOnly policy)
│       │   │       ├── Posts.razor          /admin/posts — list of drafts + published with inline delete (Phase 4b)
│       │   │       └── AccessDenied.razor   /admin/access-denied — anonymous; cookie auth's AccessDeniedPath
│       │   ├── App.razor           HTML document shell
│       │   ├── Routes.razor        Blazor routing (AuthorizeRouteView with NotAuthorized fallback)
│       │   └── _Imports.razor      Global using directives (includes auth + Pages.Admin)
│       ├── wwwroot/               Static assets (app.css design system)
│       ├── Program.cs             DI registration, auth wiring, auto-migration, seeding
│       └── appsettings.json / appsettings.Development.json
├── tests/
│   ├── JoeBlogs.Core.Tests/
│   │   └── Services/        PostServiceTests.cs (26 tests), TagServiceTests.cs (16 tests)
│   ├── JoeBlogs.Infrastructure.Tests/
│   │   ├── SqliteDbContextFactory.cs   IDbContextFactory<BlogDbContext> for integration tests
│   │   ├── Data/            BlogDbContextTests.cs, UnitOfWorkTests.cs
│   │   └── Repositories/    PostRepositoryTests.cs, TagRepositoryTests.cs
│   └── JoeBlogs.Web.Tests/
│       ├── Authorization/   EmailAllowListHandlerTests.cs (8 tests)
│       └── Components/      PostCardTests.cs (7), TagCloudTests.cs (5), TagPillTests.cs (2),
│                            Layout/LoginDisplayTests.cs (2), Layout/BlazorErrorUITests.cs (5),
│                            Pages/Admin/DashboardTests.cs (5), Pages/Admin/AccessDeniedTests.cs (2),
│                            Pages/Admin/PostsTests.cs (9)
├── .github/
│   └── agents/               update-docs.agent.md
└── .planning/
    ├── plan.md
    └── walkthrough.md
```

**Build**: ✅ Succeeds with 0 errors (NU1510 informational warnings only)
**Tests**: ✅ 131 passed (42 Core + 44 Infrastructure + 45 Web), 0 failed

---

## Phase 4a: Admin Auth Scaffolding

Phase 4 (Admin Backend) was sliced into smaller PRs — see `plan.md`. Phase 4a establishes the **auth boundary**: anonymous traffic to `/admin/*` is challenged via Microsoft Entra ID, and only signed-in users on a configured email allow-list reach the admin area. Subsequent slices (4b–4e) build the editorial UI on top of this boundary.

### Mental model — how Blazor Web App auth works

If you've never wired auth into a Blazor Web App before, this section is the foundation. Skip it if you already know the pieces.

**Three things participate in every authenticated request:**

1. **An authentication scheme** — the protocol and middleware that turns "this is a stranger" into "this is Joe". For Entra ID we use **OpenID Connect** (OIDC). Microsoft.Identity.Web wires it for us behind one extension method.
2. **A cookie** — once you've signed in via OIDC, the server drops an encrypted cookie on your browser. Subsequent requests don't talk to Microsoft each time; the cookie is the proof. ASP.NET Core's cookie scheme handles this; Microsoft.Identity.Web pairs it with OIDC automatically.
3. **An authorization policy** — a named rule that says "to access X, the user must satisfy Y". We have one policy: `AdminOnly` — must be authenticated AND email is on the allow-list.

**Two extra pieces unique to Blazor Server interactivity:**

4. **`CascadingAuthenticationState`** — Blazor's way of pushing the current user (a `Task<AuthenticationState>`) down through the component tree as a cascading value. Components can subscribe via `<AuthorizeView>` or `[CascadingParameter] AuthenticationStateTask`.
5. **`AuthorizeRouteView`** — replaces the default `RouteView` in `Routes.razor`. It honours `[Authorize]` attributes on page components: if the policy fails, it renders the `<NotAuthorized>` template slot instead of the page itself.

**The flow (anonymous user visits `/admin/dashboard`):**

```
Browser  ──GET /admin/dashboard──▶  ASP.NET Core
                                         │
                              [Authorize(Policy = "AdminOnly")] on Dashboard.razor
                                         │ policy fails (not authenticated)
                                         ▼
                       OIDC challenge — redirect browser to login.microsoftonline.com
                                         │
Browser ── follows redirect ─────────▶ Microsoft sign-in page
       ◀── user signs in, Microsoft redirects back to /signin-oidc with token
                                         │
                              Microsoft.Identity.Web validates token,
                              extracts claims, drops auth cookie
                                         │
                       Redirect back to /admin/dashboard
                                         │
                              [Authorize(Policy = "AdminOnly")] re-checks
                                         │ — RequireAuthenticatedUser ✓
                                         │ — EmailAllowListHandler:
                                         │     read claims (email/preferred_username/upn)
                                         │     compare case-insensitively to AllowedEmails
                                         ▼
                          ✓ allowed → render Dashboard.razor
                          ✗ wrong email → middleware Forbid → cookie handler
                                          redirects to /admin/access-denied (our Blazor page)
```

That's the whole picture. Everything below is implementation detail.

### 1. NuGet packages added to `JoeBlogs.Web.csproj`

```xml
<PackageReference Include="Microsoft.Identity.Web" Version="4.8.0" />
<PackageReference Include="Microsoft.Identity.Web.UI" Version="4.8.0" />
<!-- Override Identity.Web 4.8.0's transitive 10.0.0 to patch GHSA-9mv3-2cwr-p262 -->
<PackageReference Include="Microsoft.AspNetCore.DataProtection" Version="10.0.7" />
<PackageReference Include="Microsoft.AspNetCore.DataProtection.Abstractions" Version="10.0.7" />
```

- `Microsoft.Identity.Web` — wraps OIDC + cookie auth + Microsoft Identity client (MSAL) into one ergonomic API.
- `Microsoft.Identity.Web.UI` — ships ready-made `/MicrosoftIdentity/Account/SignIn` and `/MicrosoftIdentity/Account/SignOut` controller endpoints. We just `MapControllers()` and they appear.
- The two `DataProtection` references are a security pin — `Identity.Web 4.8.0` pulls in `DataProtection 10.0.0` transitively, which has CVE GHSA-9mv3-2cwr-p262. We override to `10.0.7` (patched). NU1510 informational warnings on these are expected (the runtime's shared framework would normally provide them — pinning is belt-and-braces for build-time package graph).

### 2. The authorization handler — `Authorization/EmailAllowListHandler.cs`

This is the only piece of *custom* auth code. Everything else is library wiring.

```csharp
public class EmailAllowListHandler : AuthorizationHandler<EmailAllowListRequirement>
{
    private static readonly string[] EmailClaimTypes =
        { ClaimTypes.Email, "preferred_username", "upn" };

    private readonly IOptionsMonitor<AdminOptions> _options;

    public EmailAllowListHandler(IOptionsMonitor<AdminOptions> options) => _options = options;

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        EmailAllowListRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true) return Task.CompletedTask;

        var email = GetEmail(context.User);
        if (string.IsNullOrWhiteSpace(email)) return Task.CompletedTask;

        var allowed = _options.CurrentValue.AllowedEmails ?? Array.Empty<string>();
        if (allowed.Any(a => string.Equals(a, email, StringComparison.OrdinalIgnoreCase)))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
    // ...GetEmail walks EmailClaimTypes, returns first non-empty value
}
```

Why three claim types? Entra emits the user's email under different keys depending on what scopes you requested and whether the user has a verified email. Order matters: prefer `email`, fall back to `preferred_username` (almost always populated for work/school accounts), then `upn`. Not finding any → deny.

The handler is paired with `EmailAllowListRequirement` (an empty marker class) and `AdminOptions` (a POCO bound from configuration). The requirement is referenced by name when we register the policy; the handler is registered as a singleton with DI.

### 3. Wiring into `Program.cs`

Three blocks added before `var app = builder.Build();`:

```csharp
// Authentication (Microsoft Entra ID via OpenID Connect)
builder.Services
    .AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));

builder.Services.AddControllersWithViews()
    .AddMicrosoftIdentityUI();

// Authorization (admin email allow-list policy)
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection("Admin"));
builder.Services.AddSingleton<IAuthorizationHandler, EmailAllowListHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.Requirements.Add(new EmailAllowListRequirement());
    });
});

builder.Services.AddCascadingAuthenticationState();
```

- `AddMicrosoftIdentityWebApp` reads the `AzureAd` config section and configures both OIDC (sign-in) and cookie (subsequent requests) handlers.
- `AddControllersWithViews().AddMicrosoftIdentityUI()` registers the controller routes for `/MicrosoftIdentity/Account/SignIn` and `/MicrosoftIdentity/Account/SignOut`. They aren't usable until we also call `app.MapControllers()` later.
- `Configure<AdminOptions>` binds the `Admin` config section to our POCO so `IOptionsMonitor<AdminOptions>` works.
- The `AdminOnly` policy combines two requirements: `RequireAuthenticatedUser` (built-in, fast-fails anonymous users) plus our `EmailAllowListRequirement`.
- `AddCascadingAuthenticationState` is the Blazor-Server-specific wiring that flows the auth state down through the component tree.

Two middleware lines added after `UseHttpsRedirection` (order matters):

```csharp
app.UseAuthentication();   // turn the cookie/OIDC token into a ClaimsPrincipal
app.UseAuthorization();    // enforce policies
```

And one new endpoint mapping after the Blazor render mode line:

```csharp
app.MapControllers();      // exposes /MicrosoftIdentity/Account/SignIn|SignOut
```

### 4. Routing changes — `Components/Routes.razor`

The default `RouteView` was swapped for `AuthorizeRouteView`, and a `<NotAuthorized>` slot was added pointing at our `AccessDenied` component:

```razor
<Router AppAssembly="typeof(Program).Assembly" NotFoundPage="typeof(Pages.NotFound)">
    <Found Context="routeData">
        <AuthorizeRouteView RouteData="routeData" DefaultLayout="typeof(Layout.MainLayout)">
            <NotAuthorized>
                <AccessDenied />
            </NotAuthorized>
        </AuthorizeRouteView>
        <FocusOnNavigate RouteData="routeData" Selector="h1" />
    </Found>
</Router>
```

This is the single behavioural change for routing: pages decorated with `[Authorize]` (or `[Authorize(Policy = "...")]`) now go through the `AuthorizeRouteView`, which honours the attribute. If the user fails the policy, the `<NotAuthorized>` template renders instead of the page body — but routing does *not* automatically issue an OIDC challenge for anonymous users. That comes from `RequireAuthenticatedUser` in the policy combined with the OIDC challenge scheme registered in `Program.cs`.

### 5. The admin dashboard — `Components/Pages/Admin/Dashboard.razor`

```razor
@page "/admin/dashboard"
@attribute [Authorize(Policy = "AdminOnly")]
@rendermode InteractiveServer

<PageTitle>Admin · Dashboard</PageTitle>
<h1>Admin dashboard</h1>

<AuthorizeView>
    <Authorized>
        <p>Welcome, @context.User.Identity?.Name.</p>
    </Authorized>
</AuthorizeView>
```

Two attributes do all the work:

- `@page "/admin/dashboard"` — registers the route.
- `@attribute [Authorize(Policy = "AdminOnly")]` — binds the page to the `AdminOnly` policy. Anonymous → OIDC challenge. Authenticated-but-not-on-allow-list → `<AccessDenied />` via routing.

Inside the body, `<AuthorizeView>` is a different mechanism — it lets you conditionally render *parts* of a component based on auth state without affecting routing. The `<Authorized>` block only renders when the user is signed in.

### 6. The fallback page — `Components/Pages/Admin/AccessDenied.razor`

A routable Razor component at `/admin/access-denied`:

```razor
@page "/admin/access-denied"

<PageTitle>Not authorised</PageTitle>
<h1>Not authorised</h1>
<p>You don't have access to this area.</p>
<a href="/MicrosoftIdentity/Account/SignOut">Sign out</a>
```

It's the target of the cookie auth handler's `AccessDeniedPath` (configured in `Program.cs`). When middleware short-circuits a forbidden request (signed in but not on the allow-list), the user is redirected here. The "Sign out" link lets them clear the cookie and try a different account.

Originally named `NotAuthorized`, it was renamed to `AccessDenied` because the original collided with the `<NotAuthorized>` template parameter on `AuthorizeRouteView` (RZ10012).

### 6a. Why we configure `CookieAuthenticationOptions.AccessDeniedPath`

In .NET 10 Blazor Web App with server-side rendering, the `[Authorize]` attribute on a routable component is enforced by the **authorization middleware** (because each `@page` becomes its own endpoint with metadata), not by the Blazor component tree. So when the policy fails, middleware short-circuits with `Forbid()` *before* `AuthorizeRouteView` ever gets a chance to render its `<NotAuthorized>` slot.

The cookie auth handler turns that `Forbid` into an HTTP redirect. By default it redirects to `/MicrosoftIdentity/Account/AccessDenied` — a controller endpoint shipped with `Microsoft.Identity.Web.UI` that renders a generic page. We override `AccessDeniedPath` in `Program.cs` to point at our Blazor route instead:

```csharp
builder.Services.Configure<CookieAuthenticationOptions>(
    CookieAuthenticationDefaults.AuthenticationScheme,
    options => options.AccessDeniedPath = "/admin/access-denied");
```

The `AuthorizeRouteView`'s `<NotAuthorized>` slot is still wired (it's the right thing for client-side state changes — e.g. an interactive component re-evaluates auth state mid-session) but isn't the primary path for unauthorized navigation.

### 7. The header sign-in/out indicator — `Components/Layout/LoginDisplay.razor`

```razor
<AuthorizeView>
    <Authorized>
        <span class="jb-user">@context.User.Identity?.Name</span>
        <a class="jb-signout" href="/MicrosoftIdentity/Account/SignOut">sign out</a>
    </Authorized>
    <NotAuthorized>
        <a class="jb-signin" href="/MicrosoftIdentity/Account/SignIn">sign in</a>
    </NotAuthorized>
</AuthorizeView>
```

Embedded into `SiteHeader.razor` inside the existing `.jb-subhead-links` span, after the `· github` link. Scoped CSS in `SiteHeader.razor.css` uses `::deep` to style the rendered child markup.

### 8. Configuration shape — `appsettings.json` (and `.Development.json`)

Empty placeholders only — never commit real values:

```json
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "Domain": "",
    "TenantId": "",
    "ClientId": "",
    "CallbackPath": "/signin-oidc",
    "SignedOutCallbackPath": "/signout-callback-oidc"
  },
  "Admin": {
    "AllowedEmails": []
  }
}
```

Real values live in `dotnet user-secrets` for local dev, and Azure App Service Configuration / Key Vault in production.

### 9. Tests added

All TDD — failing test first, then production code.

- **`tests/JoeBlogs.Web.Tests/Authorization/EmailAllowListHandlerTests.cs`** (8 tests, plain xUnit + Moq)
  - Authorises via `email`, `preferred_username`, `upn` claims
  - Authorises case-insensitively
  - Denies when email not in allow-list
  - Denies when no email-style claim is present
  - Denies when allow-list is empty
  - Denies when user is unauthenticated
- **`tests/JoeBlogs.Web.Tests/Components/Pages/Admin/DashboardTests.cs`** (3 tests, bUnit + auth context)
  - Renders welcome + user name when authorized
  - Does not render welcome when anonymous
  - Renders the "Admin dashboard" h1
- **`tests/JoeBlogs.Web.Tests/Components/Pages/Admin/AccessDeniedTests.cs`** (2 tests, bUnit)
  - Renders the heading
  - Renders the sign-in link
- **`tests/JoeBlogs.Web.Tests/Components/Layout/LoginDisplayTests.cs`** (2 tests, bUnit + auth context)
  - Anonymous → shows sign-in link, no sign-out
  - Authenticated → shows username + sign-out, no sign-in

bUnit's `this.AddAuthorization()` (extension on `BunitContext`) returns a fake `BunitAuthorizationContext` with `SetAuthorized("email")` / `SetNotAuthorized()` helpers — the same `<AuthorizeView>` your component uses in production renders correctly inside the test because bUnit registers a fake `AuthenticationStateProvider`.

### 10. Local Entra ID setup — what to put in user-secrets

You'll see `IDW10106: The 'ClientId' option must be provided` until you do this. Walk through the steps in `README.md` → "Local Entra ID Setup". Briefly:

1. Register a single-tenant app in the Azure portal.
2. Add Web redirect URI `https://localhost:5001/signin-oidc` and front-channel logout URL `https://localhost:5001/signout-callback-oidc`.
3. Copy Tenant ID, Client ID, and tenant Domain from the app's overview blade.
4. From `src/JoeBlogs.Web/`:
   ```
   dotnet user-secrets init
   dotnet user-secrets set "AzureAd:TenantId" "<your-tenant-guid>"
   dotnet user-secrets set "AzureAd:ClientId" "<your-app-client-id>"
   dotnet user-secrets set "AzureAd:Domain"   "<your-tenant-domain>"
   dotnet user-secrets set "Admin:AllowedEmails:0" "<your-email>"
   ```
5. Run the app — `/admin/dashboard` now triggers an OIDC redirect, and after sign-in you land on the dashboard if your email is on the allow-list.

### 11. Verification

```
dotnet test           # 115 passed (42 Core + 44 Infrastructure + 29 Web)
docker compose build  # Dockerfile builds clean with new packages
```

**Build**: ✅ Succeeds with 0 errors (NU1510 informational warnings only)
**Tests**: ✅ 115 passed, 0 failed

---

## Phase 4b: Admin post list + delete

Phase 4b is the first editorial slice on top of the auth boundary established in 4a. It introduces a single page — `/admin/posts` — that lists every post (drafts and published) and lets the owner delete any of them with an inline confirmation step. There is no new domain code: `PostService` already exposed `GetAllPostsAsync` and `DeletePostAsync` from Phase 1.

### Why a separate page (not the dashboard)

Keeping the listing on its own route lets the dashboard stay a thin landing page and lets each subsequent slice (4c create, 4d edit, 4e tags) live alongside `/admin/posts` rather than pile features into one component.

### The page — `Components/Pages/Admin/Posts.razor`

- `@page "/admin/posts"` and `@attribute [Authorize(Policy = "AdminOnly")]` — the same policy used by the dashboard
- `@rendermode InteractiveServer` so button clicks run server-side without a page reload
- `@inject PostService` — list and delete go through the existing service
- Toolbar mirrors the dashboard: a "← dashboard" back link on the left, `<LoginDisplay />` on the right
- A semantic `<table>` with columns: Title · Type · Status · Published · Actions
- Status is rendered as a small pill — `Published` (filled) or `Draft` (outline) — using the shared `--pill-bg` / `--rule` tokens
- Empty state ("No posts yet.") replaces the table when there are no rows
- Loading state ("Loading…") covers the brief moment before `OnInitializedAsync` resolves

### Delete confirmation

Each row has a `Delete` button. Clicking it sets `_pendingDeleteId = post.Id` and re-renders that row with a "Delete this post?" prompt plus `Confirm` and `Cancel` buttons. Confirming calls `PostService.DeletePostAsync(id)` and reloads the list; cancelling clears the pending id. Only one row can be in the confirmation state at a time — clicking `Delete` on a different row simply moves the prompt.

The confirmation lives inline in the table row rather than in a modal — it keeps the UI server-rendered without JS interop and matches the minimalist visual style of the rest of the site.

### Dashboard nav

`Dashboard.razor` gains a small `<nav>` with one link (`Manage posts` → `/admin/posts`). This is the only entry point for the new page; subsequent phases will add `New post` and `Manage tags` alongside it.

### Admin layout split

The admin pages outgrew `MainLayout`'s two-column grid (the post table was bleeding into the sidebar), so a dedicated `AdminLayout.razor` was added under `Components/Layout/`. It keeps `SiteHeader` and `SiteFooter` but drops `Sidebar` entirely and gives `<main>` the full content width. Both `Dashboard.razor` and `Posts.razor` opt in via `@layout AdminLayout`.

### BlazorErrorUI extraction (bug fix)

Splitting layouts surfaced a bug: the "An unhandled error has occurred." banner was permanently visible on `/admin/*`. The cause was Blazor scoped CSS — `MainLayout.razor.css` carried a `#blazor-error-ui { display: none; ... }` rule whose `b-XXX` scope id only matched MainLayout-rendered elements, so the duplicated div in `AdminLayout` had no styling at all.

Rather than copy the rule, the div was extracted into a shared `BlazorErrorUI.razor` component (with its own scoped CSS) and the hidden default was promoted into the markup via the HTML `hidden` attribute — this makes the hidden state intrinsic to the component and testable in bUnit. Blazor's framework JS still reveals the banner on a circuit error by setting `style.display = 'block'`, which overrides the UA `[hidden]` rule.

`BlazorErrorUITests.cs` (5 tests) covers: the div is rendered, `hidden` is present by default, `data-nosnippet` is present, the reload link points at `.`, and the dismiss control is rendered.

### Tests — `tests/JoeBlogs.Web.Tests/Components/Pages/Admin/PostsTests.cs`

Nine bUnit tests, all using a real `PostService` constructed with mocked `IPostRepository` / `ITagRepository` / `IUnitOfWork` — no production interface had to be added. The auth context is set to `admin@example.com` in the test class constructor so the page renders fully.

| Test | What it asserts |
|------|------------------|
| `Posts_renders_heading` | `<h1>` text is "Posts" |
| `Posts_renders_empty_state_when_no_posts` | "No posts yet" appears when the repo returns an empty list |
| `Posts_renders_each_post_title` | Both a draft and a published post show up in the markup |
| `Posts_renders_published_and_draft_status` | Both pill labels are rendered |
| `Posts_renders_a_delete_button_per_post` | Two `button.jb-admin-delete` elements for two posts |
| `Clicking_delete_shows_confirmation_for_that_row` | Confirm/Cancel buttons appear after clicking Delete |
| `Cancelling_delete_hides_the_confirmation` | Confirm button is gone after Cancel |
| `Confirming_delete_calls_the_service_and_removes_the_row` | `DeleteAsync` + `SaveChangesAsync` invoked once; row gone; empty state shown |
| `Posts_links_back_to_admin_dashboard` | A link with `href="/admin/dashboard"` is present |

`DashboardTests` gains one additional test (`Dashboard_renders_link_to_manage_posts_when_authorized`) to lock in the new dashboard nav entry.

### Verification

```
dotnet test           # 126 passed (42 Core + 44 Infrastructure + 40 Web)
```

**Build**: ✅ Succeeds with 0 errors
**Tests**: ✅ 126 passed, 0 failed

---

## Phase 4c: Admin post create

Phase 4c is the second editorial slice. It introduces `/admin/posts/new`, a single-page form that creates a post (draft or published) using the existing `PostService.CreatePostAsync` plumbing from Phase 1. No new domain code or migrations are required.

### The page — `Components/Pages/Admin/NewPost.razor`

A single `EditForm` bound to a `CreatePostDto` model:

- **Title** (`InputText`) — `[Required]`, max 200 chars (DTO-level annotations).
- **Type** (`InputSelect<PostType>`) — Long / Short.
- **Summary** (`InputTextArea`) — optional, max 500 chars.
- **Content** (`InputTextArea`) — `[Required]`, Markdown source. The textarea uses a monospace font and is sized for comfortable editing (18 rows by default, vertically resizable).
- **Tags** — a `<fieldset>` rendering one checkbox per tag returned by `TagService.GetAllTagsAsync()`. Tag IDs are added/removed from `_model.TagIds` via a small `ToggleTag` handler.
- **Publish toggle** (`InputCheckbox`) — bound to `IsPublished`. Defaults to **off** (draft). The hint text under it spells out the default explicitly.

Validation uses `<DataAnnotationsValidator />` with per-field `<ValidationMessage>`s. The submit button is disabled while `_isSubmitting` is true to prevent double-posts. On success, the page navigates to `/admin/posts`; on exception, the error message is rendered into a `role="alert"` paragraph and the button re-enables.

The page is decorated with `[Authorize(Policy = "AdminOnly")]` and uses `AdminLayout` — same as the rest of the admin area.

### Posts list nav

`Posts.razor` gains a `+ New post` link in the heading row, styled as a soft outlined button. It points at `/admin/posts/new`.

### Tests — `tests/JoeBlogs.Web.Tests/Components/Pages/Admin/NewPostTests.cs`

Nine bUnit tests cover the new page:

- Heading and core form fields render.
- One checkbox is rendered per tag returned by `TagService`.
- Empty-tags state renders an "No tags available" hint.
- "← posts" link points back to `/admin/posts`.
- Submitting an empty form shows validation messages and does **not** call `IPostRepository.AddAsync`.
- Submitting a valid form calls `AddAsync`, persists via `IUnitOfWork.SaveChangesAsync`, and navigates to `/admin/posts`.
- Ticking the publish checkbox creates a published post (`IsPublished == true`, `PublishedAt != null`).
- Selecting a tag includes it in the created post's `PostTags`.

`PostService` and `TagService` are constructed in the test fixture against `Mock<IPostRepository>`, `Mock<ITagRepository>`, and `Mock<IUnitOfWork>` — no real DB, same pattern as `PostsTests`.

### Verification

```
dotnet test           # 140 passed (42 Core + 44 Infrastructure + 54 Web)
```

**Build**: ✅ Succeeds with 0 errors
**Tests**: ✅ 140 passed, 0 failed

---

## Refactor: post content model — drop Summary + manual PostType, add DisplayInFull, truncate on home page

After 4c shipped, the Post model carried two pieces of editorial drudgery that the admin shouldn't have to think about:

1. A separate `Summary` field shown on the listing instead of the actual body, which let the listing drift from the article.
2. A manual `PostType` (Long/Short) toggle that decided how the post was rendered, even though it's really just a function of length.

This refactor collapses the model around a single `Content` (Markdown) field. The home page renders Content directly. Posts longer than 2000 chars are truncated at the last whitespace ≤ 2000 with `" …"` and a `Read more →` link (the same UX previously reserved for "Long" posts). PostType becomes a derived label. A new `DisplayInFull` boolean lets the admin opt a long post out of truncation so its full Markdown body renders inline on the home page.

### Domain — `JoeBlogs.Core`

- `Models/Post.cs`: `Summary` removed. `PostType` is now a get-only computed property: `Content.Length > 2000 ? PostType.Long : PostType.Short`. New `bool DisplayInFull { get; set; }` (default `false`).
- `Services/Helpers/Excerpt.cs` (new): pure helper exposing `(string DisplayContent, bool IsTruncated) Generate(string content, bool displayInFull, int maxChars = 2000)`. If `displayInFull` is true or `content.Length <= maxChars`, returns the content unchanged. Otherwise cuts at the last whitespace at index ≤ 2000 (hard-cuts at 2000 if no whitespace), appends `" …"`, returns truncated.
- DTOs:
  - `PostDto`: `Summary` removed; `DisplayInFull` added; `PostType` retained (mapping reads the computed property).
  - `PostSummaryDto`: `Summary` removed; `DisplayContent` (string) and `IsTruncated` (bool) added (populated by the service via `Excerpt.Generate`); `DisplayInFull` surfaced for completeness; `PostType` derived.
  - `CreatePostDto` / `UpdatePostDto`: `Summary` and `PostType` inputs removed; `DisplayInFull` added.
- `Services/PostService.cs`:
  - `CreatePostAsync` / `UpdatePostAsync` no longer write `Summary` or `PostType`; they pass `DisplayInFull` through.
  - `MapToSummaryDto` calls `Excerpt.Generate(post.Content, post.DisplayInFull)` and stamps `DisplayContent` + `IsTruncated` onto the DTO.
  - `CalculateReadTime` keeps reading the full `Content` (unchanged).

### Persistence — `JoeBlogs.Infrastructure`

- `Data/BlogDbContext.cs`: `Summary` and `PostType` configuration removed. `entity.Ignore(p => p.PostType)` keeps EF from trying to persist the now-computed property. `entity.Property(p => p.DisplayInFull).IsRequired()` added.
- New migration `20260430120000_RemoveSummaryAndPostTypeAddDisplayInFull` drops the `Summary` and `PostType` columns and adds `DisplayInFull boolean NOT NULL DEFAULT false`. The matching `BlogDbContextModelSnapshot.cs` reflects the new shape.
- `DatabaseSeeder.cs`: dropped `Summary` and `PostType` initialisers. Two seeded posts are deliberately padded over 2000 chars: post 5 (DisplayInFull=false, demonstrates truncation) and post 3 (DisplayInFull=true, demonstrates the override).

### Rendering — `JoeBlogs.Web`

- `Markdown/MarkdownRenderer.cs` (new): static class wrapping a single `MarkdownPipelineBuilder().UseAdvancedExtensions().Build()` pipeline. `Render(string source) → string` is now the only place Markdig is invoked.
- `Components/Pages/BlogPost.razor`: swaps its private pipeline for `MarkdownRenderer.Render(_post.Content)`. Still renders the full body — no truncation on the article page.
- `Components/Blog/PostCard.razor`: drops the `Post.Summary` references. Renders `(MarkupString)MarkdownRenderer.Render(Post.DisplayContent)` inside `.jb-excerpt` (when `Post.IsTruncated`) or `.jb-body` (when not). The `Read more →` link is gated on `Post.IsTruncated`. The read-time badge still shows for `PostType.Long`. Root CSS class still derives `.jb-post-long` / `.jb-post-short` from the computed PostType.
- `Components/Blog/PostCard.razor.css`: `.jb-excerpt` and `.jb-body` gain `::deep` rules for block-level Markdown elements (paragraphs, headings, code, lists) so the inline rendering looks reasonable.

### Admin form

- `Components/Pages/Admin/NewPost.razor`: removed the PostType `InputSelect` and the Summary `InputTextArea`. Added a `DisplayInFull` `InputCheckbox` with hint text explaining the override. The publish toggle is unchanged.
- `Components/Pages/Admin/Posts.razor`: no code change needed — the Type column already binds to `@post.PostType`, which now resolves to the derived value automatically.

### Tests (Red → Green)

New tests written first, then made to pass:

- `tests/JoeBlogs.Core.Tests/Services/Helpers/ExcerptTests.cs` — 6 cases (under/at/over limit; word-boundary cut + `" …"`; no-whitespace hard cut; `DisplayInFull` override; empty content).
- `tests/JoeBlogs.Core.Tests/Models/PostTests.cs` — 4 cases for the computed `PostType` and the `DisplayInFull` default.
- `PostServiceTests` gains assertions that `PostSummaryDto.DisplayContent` / `IsTruncated` follow the helper rules and that `DisplayInFull` round-trips through create/update.
- `BlogDbContextTests` gains a `DisplayInFull` round-trip test plus a default-value test.
- `PostCardTests` rewritten around `DisplayContent`/`IsTruncated`: truncated-card renders Read-more, short-card renders body-only, `DisplayInFull = true` on long content renders full body without Read-more, Markdown is rendered (tests `**bold**` → `<strong>bold</strong>`).
- `NewPostTests` rewritten: PostType select and Summary textarea assertions removed; `DisplayInFull` checkbox round-trip added.
- All persistence/seeder/test fixtures had stray `Summary = ...` and `PostType = ...` initialisers stripped.

### Verification

```
dotnet test           # 165 passed (60 Core + 46 Infrastructure + 59 Web)
```

**Build**: ✅ Succeeds with 0 errors
**Tests**: ✅ 165 passed, 0 failed

Pending manual verification on a fresh DB (`docker compose up --build`): migration applies; home page shows post 3 in full (DisplayInFull) and post 5 truncated with `Read more →`; admin form has no PostType / Summary fields and the new DisplayInFull toggle round-trips.

---

## What's deferred (Phases 4d–4e)

- **4d** — `/admin/posts/edit/{id}` (will be refactored to share an editor component with 4c)
- **4e** — `/admin/tags` create + delete

Each slice is gated by the `AdminOnly` policy established in 4a — no per-page auth wiring is needed beyond `@attribute [Authorize(Policy = "AdminOnly")]`.

(Both have since shipped: `Pages/Admin/EditPost.razor` shares `Components/Admin/PostEditor.razor` with NewPost, and `Pages/Admin/Tags.razor` handles tag create + delete.)

---

## Refactor: Clean Architecture review

Implements the review in `.planning/clean-architecture-review.html` (reviewed at `2e7b3ee`). The three-project layout pointed dependencies the right way, but responsibilities sat in the wrong places. Five commits, each green:

### 1. Safety first — seeder and Markdown sanitiser

- `DatabaseSeeder.SeedAsync` used to delete every post and tag whenever there were fewer than 9 posts / 8 tags, in every environment not named Production. It now seeds **only an empty database** and never deletes. `DatabaseInitializer.InitialiseDatabaseAsync(seedSampleData)` (Infrastructure) owns migrate-and-seed; `Program.cs` passes `app.Environment.IsDevelopment()`.
- `MarkdownRenderer.Render` passes Markdig output through `HtmlSanitizer` (allow-list; heading ids and code classes kept; iframes only for HTTPS YouTube `/embed/` URLs). This meets AGENTS.md's "sanitise all Markdown-rendered HTML" rule and let `Excerpt` drop ~45 lines of HTML tag balancing — the sanitiser closes elements a truncation leaves open.
- bunit moved from `2.0.33-preview` to `2.15.2` (the preview was binary-incompatible with the AngleSharp version HtmlSanitizer needs). `.DS_Store` untracked.

### 2. Split Core into Domain + Application (move only)

- `JoeBlogs.Domain`: entities + rules; references nothing. `JoeBlogs.Application`: DTOs, repository interfaces, services; references Domain only.
- New `IPostService` / `ITagService`; components inject interfaces. Registration moved into `AddApplication()` and `AddInfrastructure(connectionString)`.
- `JoeBlogs.Architecture.Tests` (NetArchTest) fails if Domain references anything, Application depends on EF Core / ASP.NET Core / Infrastructure / Web, Infrastructure depends on Web, or any Web type other than `Program` uses Infrastructure.
- EF migration designer/snapshot files were updated to the new CLR names (`JoeBlogs.Domain.Entities.*`); the Postgres `HasPendingModelChanges()` test confirms no schema change.

### 3 + 4. Page logic → Application, rules → Domain, FluentValidation

- **Domain**: `PostRules`/`TagRules` hold each limit once (the 2000-char threshold was previously written three times). `ReadTime.Minutes`. `Slug.Generate` is public, folds accents and spells out `#`/`+` so "C#" and "C++" no longer both become `c`. `Post.Create/Edit/Publish/Unpublish/ChangeSlug` and `IsSlugFrozen` (true once published): renaming a published post no longer changes its URL.
- **Application**: `GetPublishedPostsByDayAsync(tagSlug?)` replaces the two copies of day-grouping in Home/TagPage; `GetPublishedPostBySlugAsync` returns the post plus older/newer links found in the database (previously the page loaded every published post and ran `FindIndex`) and never returns drafts; `GetPostForEditAsync` maps a post to `UpdatePostDto` for the edit form. Writes return `ServiceResult<T>`; `EditPost` now shows "Post not found" instead of reporting success when the post vanished.
- **Validation**: attribute-free DTOs; one FluentValidation validator per input (`CreatePostDtoValidator`/`UpdatePostDtoValidator` share `PostInputValidator<T>`; `CreateTagDtoValidator`). Database checks (tag ids exist; tag slug free) live in the `Database` rule set and run in the service on save; the default rule set is synchronous so `Components/Forms/FluentValidationValidator` can run it live in `EditForm`. Service errors come back inline via `ServerErrors`. `PostEditorModel` and both hand-written mappings are gone — forms bind the DTOs directly.
- **Uniqueness**: post slugs get `-2`, `-3`… on clash; duplicate tags are rejected with "A tag with this name already exists." instead of crashing the page on the unique index.
- **Errors**: admin pages log unexpected exceptions and show a generic message; they no longer echo `ex.Message` (which leaked EF/Npgsql text).
- **Save path**: `PostRepository.AddAsync/UpdateAsync(post, tagIds)` load the requested tags in one query (throwing on unknown ids), sync join rows, and return the post with tag names — replacing a `GetByIdAsync` per tag plus a read-back. Deletes use `ExecuteDeleteAsync` with the DB cascade. Unused members removed (`GetTagByIdAsync`, `GetTagBySlugAsync`, `GetByNameAsync`, tag `UpdateAsync`). `TimeProvider` replaces `DateTime.UtcNow`.
- **Postgres tests**: repository tests are abstract contracts run on SQLite and on PostgreSQL 17 (Testcontainers). The Postgres fixture applies the real migrations; `MigrationTests` also checks the seeder against the migrated schema.

### 5. Static public pages

- Home, BlogPost, TagPage, Tags and both layouts lost `@rendermode InteractiveServer`; readers get static HTML with no SignalR circuit. "Back to top" is a plain `/current/path#top` link (a bare `#top` would resolve against `<base href="/">`).
- Missing/draft posts and unknown tags call `NavigationManager.NotFound()` → HTTP 404 with the NotFound page (was a redirect to `/not-found` with 200).

### Also

- Pinned patched transitive packages: `System.Security.Cryptography.Pkcs` 10.0.15 (Web), `System.Security.Cryptography.Xml` 10.0.15 and `SQLitePCLRaw.lib.e_sqlite3` 2.1.14 (tests). `dotnet build` reports no NU190x advisories.

### Review follow-ups

An independent review found no blockers; its minor findings were fixed test-first:

- `Excerpt` no longer treats a bare `<` (e.g. `x < 5`) as an open tag, which had shrunk such excerpts to a few characters (pre-existing).
- Sanitiser tightened: form controls, inline `style`, raw-HTML ids (ids kept on headings only, reserved page ids dropped), non-Markdig classes and sensitive iframe `allow` permissions are stripped.
- Post title length is validated after trimming, matching what is saved.
- Toggling a tag re-validates `TagIds`, clearing a stale server error (`PostEditor` now owns its `EditContext`).
- Slug race: repositories raise `DuplicateSlugException` on unique-index violations; `PostService` retries with the next free slug, `TagService` returns the friendly duplicate message.

- Second review (code-review): the tightened sanitiser had over-stripped normal Markdown output, so it now keeps `mailto:`/`tel:` links, footnote ids, `<video>`/`<audio>` media links (and Vimeo player iframes), table alignment (`text-align` only, on cells) and `loading` on images. `Excerpt` also handles `i<n`-style text and open HTML comments at the cut. Empty titles/tag names show one error (`CascadeMode.Stop`). Admin post/tag deletes catch failures, log them and show a generic message instead of killing the circuit.

### Verification

- `dotnet test`: 326 tests green (Domain 52, Application 56, Infrastructure 73 incl. 28 on PostgreSQL, Web 139, Architecture 6).
- Smoke run against a fresh PostgreSQL in Development: migrations + seed applied; `/`, `/blog/{slug}`, `/tag/csharp`, `/tags`, `/contact` → 200 with no circuit markers; draft post, unknown post and unknown tag → 404; `/admin/dashboard` → 302 to sign-in.
