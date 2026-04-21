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
│   ├── JoeBlogs.Infrastructure/ # Data layer (depends on Core)
│   │   ├── Data/               # BlogDbContext, Migrations
│   │   └── Repositories/       # PostRepository, TagRepository, UnitOfWork
│   └── JoeBlogs.Web/           # UI layer (depends on Core + Infrastructure)
│       ├── Components/         # Blazor components
│       └── Pages/              # Public + Admin pages
├── tests/
│   ├── JoeBlogs.Core.Tests/    # Unit tests (xUnit + Moq + FluentAssertions)
│   ├── JoeBlogs.Infrastructure.Tests/ # Integration tests (in-memory DB)
│   └── JoeBlogs.Web.Tests/     # bUnit component tests
├── JoeBlogs.sln
├── AGENTS.md                   # This file
└── README.md
```

## Conventions

- **TDD**: Every feature follows Red/Green/Refactor. Write failing tests first.
- **Naming**: PascalCase for public members, camelCase for private fields with underscore prefix (`_postRepository`).
- **Async**: All repository and service methods are async (return `Task<T>`).
- **Slugs**: URL-friendly slugs are generated from titles (lowercase, hyphens, no special chars).
- **DTOs**: Domain models are never exposed directly to the UI; always map through DTOs.
- **Nullable reference types**: Enabled project-wide.

## Testing

- **Framework**: xUnit
- **Mocking**: Moq
- **Assertions**: FluentAssertions
- **Component tests**: bUnit
- **Run all tests**: `dotnet test` from solution root

## Key Dependencies

| Package | Project | Purpose |
|---------|---------|---------|
| Moq | Core.Tests | Mocking interfaces |
| FluentAssertions | Core.Tests | Readable assertions |
| Npgsql.EntityFrameworkCore.PostgreSQL | Infrastructure | PostgreSQL provider |
| Microsoft.Identity.Web | Web | Entra ID auth |
| Markdig | Web | Markdown rendering |
| bunit | Web.Tests | Blazor component testing |
