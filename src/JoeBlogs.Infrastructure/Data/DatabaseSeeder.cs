using JoeBlogs.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Data;

public static class DatabaseSeeder
{
    private const int ExpectedPostCount = 9;
    private const int ExpectedTagCount = 8;

    public static async Task SeedAsync(BlogDbContext context)
    {
        var postCount = await context.Posts.CountAsync();
        var tagCount = await context.Tags.CountAsync();

        if (postCount >= ExpectedPostCount && tagCount >= ExpectedTagCount)
            return;

        // Clear stale seed data so we can re-seed cleanly
        if (postCount > 0 || tagCount > 0)
        {
            context.PostTags.RemoveRange(await context.PostTags.ToListAsync());
            context.Posts.RemoveRange(await context.Posts.ToListAsync());
            context.Tags.RemoveRange(await context.Tags.ToListAsync());
            await context.SaveChangesAsync();
        }

        // Tags
        var csharpTag = new Tag { Name = "C#", Slug = "csharp", CreatedAt = DateTime.UtcNow };
        var blazorTag = new Tag { Name = "Blazor", Slug = "blazor", CreatedAt = DateTime.UtcNow };
        var dotnetTag = new Tag { Name = ".NET", Slug = "dotnet", CreatedAt = DateTime.UtcNow };
        var efCoreTag = new Tag { Name = "EF Core", Slug = "ef-core", CreatedAt = DateTime.UtcNow };
        var writingTag = new Tag { Name = "Writing", Slug = "writing", CreatedAt = DateTime.UtcNow };
        var toolsTag = new Tag { Name = "Tools", Slug = "tools", CreatedAt = DateTime.UtcNow };
        var notesTag = new Tag { Name = "Notes", Slug = "notes-to-self", CreatedAt = DateTime.UtcNow };
        var sideProjectTag = new Tag { Name = "Side Project", Slug = "side-project", CreatedAt = DateTime.UtcNow };

        context.Tags.AddRange(csharpTag, blazorTag, dotnetTag, efCoreTag, writingTag, toolsTag, notesTag, sideProjectTag);

        var now = DateTime.UtcNow;
        var day1 = now;
        var day2 = now.AddDays(-2);
        var day3 = now.AddDays(-5);
        var day4 = now.AddDays(-8);

        // Day 1 — today
        var post1 = new Post
        {
            Title = "Getting Started with Blazor",
            Slug = "getting-started-with-blazor",
            Content = "Blazor is a framework for building interactive web UIs using C# instead of JavaScript. " +
                      "In this post, we'll explore the basics of Blazor Server and how to get started with your first component.\n\n" +
                      "## Why Blazor?\n\n" +
                      "Blazor lets you build interactive web applications using C# and .NET, sharing code between server and client. " +
                      "If you're already comfortable with C#, you can leverage your existing skills without learning a new language.\n\n" +
                      "## Your First Component\n\n" +
                      "A Blazor component is a `.razor` file that combines HTML markup with C# code. Here's a minimal counter component:\n\n" +
                      "The `@code` block holds the C# logic, while the markup above it defines the UI. " +
                      "Blazor takes care of re-rendering the component whenever the state changes.\n\n" +
                      "## Interactive Server vs WebAssembly\n\n" +
                      "Blazor Server runs your components on the server and sends UI updates over a SignalR connection. " +
                      "Blazor WebAssembly runs everything in the browser via a .NET runtime compiled to Wasm. " +
                      "For most projects, *Interactive Server* is the simpler starting point — no download delay, full access to server resources, " +
                      "and the programming model is identical.\n\n" +
                      "Pick whichever suits your deployment story. You can always switch later.",
            IsPublished = true,
            PublishedAt = day1,
            CreatedAt = day1,
            UpdatedAt = day1
        };

        var post2 = new Post
        {
            Title = "TIL: Partial unique indexes",
            Slug = "til-partial-unique-indexes",
            Content = "TIL: in Postgres, a partial unique index lets you enforce \"one active row per user\" without a full join table. Wish I had known this two refactors ago.",
            IsPublished = true,
            PublishedAt = day1.AddHours(-2),
            CreatedAt = day1.AddHours(-2),
            UpdatedAt = day1.AddHours(-2)
        };

        // Day 2 — two days ago.
        // post3 is intentionally over 2000 characters AND has DisplayInFull = true,
        // so it demonstrates the override: the home page renders the full Markdown body inline,
        // with no "Read more" link.
        var post3 = new Post
        {
            Title = "Entity Framework Core Best Practices",
            Slug = "entity-framework-core-best-practices",
            Content = "Entity Framework Core is the go-to ORM for .NET developers. " +
                      "Here are some best practices to keep your data access layer clean and performant.\n\n" +
                      "## Use AsNoTracking for Read-Only Queries\n\n" +
                      "When you don't need to update entities, use `AsNoTracking()` to improve performance. " +
                      "This skips the change tracker, reducing memory usage and speeding up queries. " +
                      "It is one of the cheapest wins available in any non-trivial EF Core codebase, and the failure mode " +
                      "(tracked entities mutated by accident) is exactly the kind of subtle bug that survives code review.\n\n" +
                      "## Keep DbContext Lifetimes Short\n\n" +
                      "Register your `DbContext` as scoped (the default) and avoid holding onto it across multiple requests. " +
                      "Long-lived contexts accumulate tracked entities and can lead to subtle bugs. In Blazor Server in particular, " +
                      "where a circuit can outlive a single page interaction by hours, prefer `IDbContextFactory<T>` and create " +
                      "a short-lived context per operation. The cost is negligible; the concurrency safety it buys is significant.\n\n" +
                      "## Use Migrations for Schema Changes\n\n" +
                      "Always use EF Core migrations rather than modifying the database by hand. " +
                      "This keeps your schema version-controlled and reproducible across environments. " +
                      "If you find yourself reaching for psql to make a quick change, that change still belongs in a migration — " +
                      "the time you save now is borrowed from a future deployment that will fail mysteriously.\n\n" +
                      "## Configure Entities with Fluent API\n\n" +
                      "Prefer `OnModelCreating` with the Fluent API over data annotations for complex configurations. " +
                      "It keeps your domain models clean and separates persistence concerns. Annotations are fine for simple " +
                      "validation, but the moment you need conditional indexes, custom value converters, or owned-type wiring, " +
                      "the Fluent API wins on every dimension that matters.",
            DisplayInFull = true,
            IsPublished = true,
            PublishedAt = day2,
            CreatedAt = day2,
            UpdatedAt = day2
        };

        var post4 = new Post
        {
            Title = "Simplicity wins again",
            Slug = "simplicity-wins-again",
            Content = "Replaced our entire cron stack with a 40-line shell script and a single systemd timer. Two weeks later: zero pages. The simplest thing that could possibly work, etc.",
            IsPublished = true,
            PublishedAt = day2.AddHours(-3),
            CreatedAt = day2.AddHours(-3),
            UpdatedAt = day2.AddHours(-3)
        };

        // Day 3 — five days ago.
        // post5 is intentionally over 2000 characters with DisplayInFull = false,
        // so the home page truncates it at ~2000 chars + " …" and shows a "Read more →" link.
        var post5 = new Post
        {
            Title = "On the Quiet Pleasure of Writing for Nobody",
            Slug = "on-the-quiet-pleasure-of-writing-for-nobody",
            Content = "I started this blog with no intention of telling anyone about it. " +
                      "I bought the domain on a Sunday, threw a flat-file generator at it, " +
                      "and pushed the first post into the void on a Tuesday lunchtime in November.\n\n" +
                      "Five months in, that is still mostly true. There is no analytics. There is no mailing list. " +
                      "There is a feed, which is read by maybe four people, two of whom are me on different devices.\n\n" +
                      "## What Changes When Nobody Is Watching\n\n" +
                      "The first thing is that you start writing in your own voice. Not the voice you use at work, " +
                      "not the voice you use on social media, but the slightly stranger one you reach for when you are " +
                      "talking to a friend who already knows the boring parts.\n\n" +
                      "The second is that you stop drafting for the imaginary critic. " +
                      "The post about the SQLite schema for this site is two thousand words long because that is how long " +
                      "it took to explain. The post about the dal is three sentences because that is how long it took to explain.\n\n" +
                      "The third is harder to describe. *You begin to enjoy the writing again*. " +
                      "The metric is not the audience; it is whether you, the only known reader, " +
                      "finished the piece feeling clearer than when you started.\n\n" +
                      "## A Small Case for Slowness\n\n" +
                      "I think the modern internet has lost the plot on what personal sites are *for*. " +
                      "They are not products. They are not businesses. They are commonplace books with a public-facing wall. " +
                      "The wall is incidental.\n\n" +
                      "If you are thinking about starting one: don't tell anyone. Don't put a tracker on it. " +
                      "Don't put a comments form on it. Don't put a subscribe box on it. " +
                      "Just write the thing, push it, and wait until you have written ten more before you decide " +
                      "whether anyone else needs to know.\n\n" +
                      "## The Pleasures Compound\n\n" +
                      "There is something quietly liberating about the fact that nobody is watching. " +
                      "You can publish a half-formed thought on Tuesday and replace it with a better one on Friday. " +
                      "You can write a thousand words about a niche EF Core configuration quirk that maybe four engineers " +
                      "in the world will ever care about. You can change your mind in public, slowly, " +
                      "and nobody is grading you on consistency.\n\n" +
                      "I will let you know how the next five months go.",
            IsPublished = true,
            PublishedAt = day3,
            CreatedAt = day3,
            UpdatedAt = day3
        };

        var post6 = new Post
        {
            Title = "The rubber duck rule",
            Slug = "the-rubber-duck-rule",
            Content = "New rule: if I cannot explain a bug to the rubber duck in two sentences, I have not understood the bug. Today I learned this for the eleventh time.",
            IsPublished = true,
            PublishedAt = day3.AddHours(-4),
            CreatedAt = day3.AddHours(-4),
            UpdatedAt = day3.AddHours(-4)
        };

        // Day 4 — eight days ago
        var post7 = new Post
        {
            Title = "Notes from a Weekend with SQLite's JSON1",
            Slug = "notes-from-a-weekend-with-sqlite-json1",
            Content = "I built the JoeBlogs schema (Post, Tag, PostTag) over a Sunday morning. " +
                      "The interesting bit is not the relational tables — it is what JSON1 lets you avoid having tables for in the first place.\n\n" +
                      "## The Schema\n\n" +
                      "Three tables: `posts`, `tags`, and `post_tags`. Nothing surprising there. " +
                      "But for configuration, drafts metadata, and one-off settings, I used a single JSON column instead of a dedicated table.\n\n" +
                      "## When JSON Columns Make Sense\n\n" +
                      "If you are querying a field frequently or joining on it, give it a proper column. " +
                      "If it is a bag of rarely-queried metadata, JSON is fine. The rule of thumb: " +
                      "if you would not create an index on it, consider JSON.\n\n" +
                      "## Performance\n\n" +
                      "For a personal blog, none of this matters — SQLite will handle orders of magnitude more traffic " +
                      "than I will ever see. But the *habit* of thinking about data access patterns matters, " +
                      "because it transfers to bigger systems.",
            IsPublished = true,
            PublishedAt = day4,
            CreatedAt = day4,
            UpdatedAt = day4
        };

        var post8 = new Post
        {
            Title = "Walking and thinking",
            Slug = "walking-and-thinking",
            Content = "Long walk along the canal, no headphones. By mile three the prose I'd been stuck on for two days unstuck itself. There is no productivity hack as reliable as boredom.",
            IsPublished = true,
            PublishedAt = day4.AddHours(-2),
            CreatedAt = day4.AddHours(-2),
            UpdatedAt = day4.AddHours(-2)
        };

        // Draft post — not published
        var post9 = new Post
        {
            Title = "Draft: Upcoming Features in .NET 10",
            Slug = "upcoming-features-in-dotnet-10",
            Content = "This is a draft post about exciting new features coming in .NET 10.",
            IsPublished = false,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Posts.AddRange(post1, post2, post3, post4, post5, post6, post7, post8, post9);
        await context.SaveChangesAsync();

        // Add tags to posts
        context.PostTags.AddRange(
            // Post 1 — Getting Started with Blazor
            new PostTag { PostId = post1.Id, TagId = blazorTag.Id },
            new PostTag { PostId = post1.Id, TagId = csharpTag.Id },
            new PostTag { PostId = post1.Id, TagId = dotnetTag.Id },
            // Post 2 — TIL: Partial unique indexes
            new PostTag { PostId = post2.Id, TagId = efCoreTag.Id },
            new PostTag { PostId = post2.Id, TagId = notesTag.Id },
            // Post 3 — EF Core Best Practices
            new PostTag { PostId = post3.Id, TagId = efCoreTag.Id },
            new PostTag { PostId = post3.Id, TagId = csharpTag.Id },
            new PostTag { PostId = post3.Id, TagId = dotnetTag.Id },
            // Post 4 — Simplicity wins
            new PostTag { PostId = post4.Id, TagId = toolsTag.Id },
            new PostTag { PostId = post4.Id, TagId = notesTag.Id },
            // Post 5 — Writing for Nobody
            new PostTag { PostId = post5.Id, TagId = writingTag.Id },
            new PostTag { PostId = post5.Id, TagId = sideProjectTag.Id },
            // Post 6 — Rubber duck rule
            new PostTag { PostId = post6.Id, TagId = notesTag.Id },
            // Post 7 — SQLite JSON1
            new PostTag { PostId = post7.Id, TagId = efCoreTag.Id },
            new PostTag { PostId = post7.Id, TagId = sideProjectTag.Id },
            // Post 8 — Walking and thinking
            new PostTag { PostId = post8.Id, TagId = writingTag.Id },
            new PostTag { PostId = post8.Id, TagId = notesTag.Id },
            // Post 9 — Draft
            new PostTag { PostId = post9.Id, TagId = dotnetTag.Id }
        );

        await context.SaveChangesAsync();
    }
}
