# AGENTS.md — JoeBlogs

## Project Overview

JoeBlogs is a personal blog application built with Blazor Web App (Interactive Server) on .NET 10. It features a public-facing blog for readers and a private admin backend secured with Microsoft Entra ID.

## Architecture

**Clean Architecture** with three layers:

- **JoeBlogs.Core** — Domain models, interfaces, DTOs, and services. No external dependencies.
- **JoeBlogs.Infrastructure** — EF Core DbContext, repository implementations, PostgreSQL.
- **JoeBlogs.Web** — Blazor Web App UI layer, pages, components, and DI configuration.

## Solution Structure

```
JoeBlogs/
├── src/
│   ├── JoeBlogs.Core/          # Domain layer (no dependencies)
│   │   ├── Models/             # Post, Tag, PostTag
│   │   ├── Interfaces/         # IPostRepository, ITagRepository, IUnitOfWork
│   │   ├── DTOs/               # PostDto, TagDto, CreatePostDto, etc.
│   │   └── Services/           # PostService, TagService
│   │       └── Helpers/        # Slug (shared slug generation)
│   ├── JoeBlogs.Infrastructure/ # Data layer (depends on Core) — no source files yet
│   └── JoeBlogs.Web/           # UI layer (depends on Core + Infrastructure)
│       ├── Components/         # Blazor components
│       └── Pages/              # Public + Admin pages
├── tests/
│   ├── JoeBlogs.Core.Tests/    # Unit tests (xUnit + Moq + FluentAssertions)
│   ├── JoeBlogs.Infrastructure.Tests/ # Integration tests (empty — Phase 2)
│   └── JoeBlogs.Web.Tests/     # bUnit component tests (empty — Phase 3)
├── .github/
│   └── agents/                 # Custom Copilot agents
├── .planning/                  # Implementation plan and walkthrough
├── JoeBlogs.slnx
├── AGENTS.md                   # This file
└── README.md
```

## Conventions

- **TDD**: Every feature follows Red/Green/Refactor. Write failing tests first.
- **Naming**: PascalCase for public members, camelCase for private fields with underscore prefix (`_postRepository`).
- **Async**: All repository and service methods are async (return `Task<T>`).
- **Slugs**: URL-friendly slugs are generated via the `Slug` helper class in `Services/Helpers/Slug.cs` (lowercase, hyphens, no special chars).
- **DTOs**: Domain models are never exposed directly to the UI; always map through DTOs.
- **Nullable reference types**: Enabled project-wide.

## Testing

- **Framework**: xUnit
- **Mocking**: Moq
- **Assertions**: FluentAssertions
- **Component tests**: bUnit
- **Run all tests**: `dotnet test` from solution root

## Key Dependencies

### Installed

| Package | Version | Project | Purpose |
|---------|---------|---------|----------|
| Moq | 4.20.72 | Core.Tests | Mocking interfaces |
| FluentAssertions | 8.9.0 | Core.Tests | Readable assertions |
| xunit | 2.9.3 | All test projects | Test framework |
| coverlet.collector | 6.0.4 | All test projects | Code coverage |

### Planned (not yet installed)

| Package | Project | Purpose |
|---------|---------|----------|
| Npgsql.EntityFrameworkCore.PostgreSQL | Infrastructure | PostgreSQL provider |
| Microsoft.Identity.Web | Web | Entra ID auth |
| Markdig | Web | Markdown rendering |
| bunit | Web.Tests | Blazor component testing |
