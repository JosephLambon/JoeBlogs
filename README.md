# JoeBlogs

A personal blog application built with Blazor Web App (.NET 10), featuring a public blog for readers and a private admin backend secured with Microsoft Entra ID.

> [!IMPORTANT]
> 🤖 **AI-Generated Code** — This project was built with **GitHub Copilot** and **Claude Opus 4.6**. All code is AI-generated and human-reviewed. Please evaluate accordingly before reusing any part of it.

## Features

- **Public blog** — Browse posts, filter by tags, read Markdown-rendered articles
- **Admin backend** — Create, edit, and delete posts and tags (owner-only access)
- **Entra ID authentication** — Single-tenant admin auth
- **PostgreSQL** — Azure Database for PostgreSQL Flexible Server with EF Core
- **TDD** — Full test coverage using xUnit, Moq, FluentAssertions, and bUnit

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL (local or Azure Flexible Server)

### Run Locally

```bash
dotnet build
dotnet test
dotnet run --project src/JoeBlogs.Web
```

## Architecture

Clean Architecture with three layers:

- **JoeBlogs.Core** — Domain models, interfaces, services
- **JoeBlogs.Infrastructure** — EF Core, repositories
- **JoeBlogs.Web** — Blazor UI

## License

Private — All rights reserved.
