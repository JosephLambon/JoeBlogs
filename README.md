# JoeBlogs

A personal blog application built with Blazor Web App (.NET 10), featuring a public blog for readers and a private admin backend secured with Microsoft Entra ID.

> [!NOTE]
> All code is AI-generated using Claude Opus 4.6 and human-reviewed. Please evaluate accordingly before reusing any part of it.

## Features

- **Public blog** — Browse posts, filter by tags, read Markdown-rendered articles
- **Admin backend** — Create, edit, and delete posts and tags (owner-only access)
- **Entra ID authentication** — Single-tenant admin auth
- **PostgreSQL** — Azure Database for PostgreSQL Flexible Server with EF Core
- **TDD** — Full test coverage using xUnit, Moq, FluentAssertions, and bUnit

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL (local or Azure Flexible Server), **or** [Docker Desktop](https://www.docker.com/products/docker-desktop/) for container-based development

### Run Locally

```bash
dotnet build
dotnet test
dotnet run --project src/JoeBlogs.Web
```

### Run with Docker

```bash
cp .env.example .env        # fill in your values
docker compose up --build    # app at http://localhost:5000
```

The Docker stack runs the Blazor app and a PostgreSQL 17 container. EF Core migrations and seed data are applied automatically in development mode.

## Architecture

Clean Architecture with three layers:

- **JoeBlogs.Core** — Domain models, interfaces, services
- **JoeBlogs.Infrastructure** — EF Core DbContext, repositories, PostgreSQL
- **JoeBlogs.Web** — Blazor UI

## Tests

99 tests across three test projects (xUnit + Moq + FluentAssertions + bUnit):

- **Core.Tests** — 42 unit tests for domain services
- **Infrastructure.Tests** — 43 integration tests for DbContext, repositories, and UnitOfWork
- **Web.Tests** — 14 bUnit component tests for PostCard, TagCloud, and TagPill

## License

Private — All rights reserved.
