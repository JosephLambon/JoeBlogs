# JoeBlogs — Phase 0 & Phase 1 Walkthrough

A linear, step-by-step walkthrough of every change made during the project scaffolding (Phase 0) and core domain implementation (Phase 1).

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

## Final State

```
JoeBlogs/
├── AGENTS.md
├── README.md
├── JoeBlogs.slnx
├── src/
│   ├── JoeBlogs.Core/
│   │   ├── Models/          Post.cs, Tag.cs, PostTag.cs
│   │   ├── Interfaces/      IPostRepository.cs, ITagRepository.cs, IUnitOfWork.cs
│   │   ├── DTOs/            PostDto.cs, PostSummaryDto.cs, TagDto.cs,
│   │   │                    CreatePostDto.cs, UpdatePostDto.cs, CreateTagDto.cs
│   │   └── Services/        PostService.cs, TagService.cs
│   │       └── Helpers/     Slug.cs (shared slug generation)
│   ├── JoeBlogs.Infrastructure/   (empty — Phase 2)
│   └── JoeBlogs.Web/             (Blazor template — Phase 3)
├── tests/
│   ├── JoeBlogs.Core.Tests/
│   │   └── Services/        PostServiceTests.cs (26 tests), TagServiceTests.cs (16 tests)
│   ├── JoeBlogs.Infrastructure.Tests/  (empty — Phase 2)
│   └── JoeBlogs.Web.Tests/            (empty — Phase 3)
├── .github/
│   └── agents/               update-docs.agent.md
└── .planning/
    ├── plan.md
    └── walkthrough.md
```

**Build**: ✅ Succeeds with 0 warnings, 0 errors
**Tests**: ✅ 42 passed, 0 failed
**Commit**: `a113d7b` on `main`
