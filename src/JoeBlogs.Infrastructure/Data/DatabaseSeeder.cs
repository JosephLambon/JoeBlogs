using JoeBlogs.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(BlogDbContext context)
    {
        if (await context.Posts.AnyAsync())
            return;

        var csharpTag = new Tag { Name = "C#", Slug = "csharp", CreatedAt = DateTime.UtcNow };
        var blazorTag = new Tag { Name = "Blazor", Slug = "blazor", CreatedAt = DateTime.UtcNow };
        var dotnetTag = new Tag { Name = ".NET", Slug = "dotnet", CreatedAt = DateTime.UtcNow };
        var efCoreTag = new Tag { Name = "EF Core", Slug = "ef-core", CreatedAt = DateTime.UtcNow };

        context.Tags.AddRange(csharpTag, blazorTag, dotnetTag, efCoreTag);

        var now = DateTime.UtcNow;

        var post1 = new Post
        {
            Title = "Getting Started with Blazor",
            Slug = "getting-started-with-blazor",
            Content = "Blazor is a framework for building interactive web UIs using C# instead of JavaScript. " +
                      "In this post, we'll explore the basics of Blazor Server and how to get started with your first component.\n\n" +
                      "## Why Blazor?\n\n" +
                      "Blazor lets you build interactive web applications using C# and .NET, sharing code between server and client.",
            Summary = "An introduction to Blazor Server and building your first interactive component.",
            IsPublished = true,
            PublishedAt = now.AddDays(-7),
            CreatedAt = now.AddDays(-7),
            UpdatedAt = now.AddDays(-7)
        };

        var post2 = new Post
        {
            Title = "Entity Framework Core Best Practices",
            Slug = "entity-framework-core-best-practices",
            Content = "Entity Framework Core is the go-to ORM for .NET developers. " +
                      "Here are some best practices to keep your data access layer clean and performant.\n\n" +
                      "## Use AsNoTracking for Read-Only Queries\n\n" +
                      "When you don't need to update entities, use `AsNoTracking()` to improve performance.",
            Summary = "Tips and best practices for using EF Core effectively in your .NET projects.",
            IsPublished = true,
            PublishedAt = now.AddDays(-3),
            CreatedAt = now.AddDays(-3),
            UpdatedAt = now.AddDays(-3)
        };

        var post3 = new Post
        {
            Title = "Draft: Upcoming Features in .NET 10",
            Slug = "upcoming-features-in-dotnet-10",
            Content = "This is a draft post about exciting new features coming in .NET 10.",
            Summary = "A preview of what's coming in .NET 10.",
            IsPublished = false,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Posts.AddRange(post1, post2, post3);
        await context.SaveChangesAsync();

        // Add tags to posts
        context.PostTags.AddRange(
            new PostTag { PostId = post1.Id, TagId = blazorTag.Id },
            new PostTag { PostId = post1.Id, TagId = csharpTag.Id },
            new PostTag { PostId = post1.Id, TagId = dotnetTag.Id },
            new PostTag { PostId = post2.Id, TagId = efCoreTag.Id },
            new PostTag { PostId = post2.Id, TagId = csharpTag.Id },
            new PostTag { PostId = post2.Id, TagId = dotnetTag.Id },
            new PostTag { PostId = post3.Id, TagId = dotnetTag.Id }
        );

        await context.SaveChangesAsync();
    }
}
