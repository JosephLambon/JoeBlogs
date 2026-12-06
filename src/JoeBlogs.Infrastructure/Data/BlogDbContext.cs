using JoeBlogs.Domain.Entities;
using JoeBlogs.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace JoeBlogs.Infrastructure.Data;

public class BlogDbContext : DbContext
{
    public BlogDbContext(DbContextOptions<BlogDbContext> options) : base(options)
    {
    }

    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<PostTag> PostTags => Set<PostTag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Post configuration
        modelBuilder.Entity<Post>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Ignore(p => p.PostType);
            entity.Ignore(p => p.IsSlugFrozen);

            entity.Property(p => p.Title)
                .IsRequired()
                .HasMaxLength(PostRules.TitleMaxLength);

            entity.Property(p => p.Slug)
                .IsRequired()
                .HasMaxLength(PostRules.SlugMaxLength);

            entity.Property(p => p.Content)
                .IsRequired();

            entity.Property(p => p.DisplayInFull)
                .IsRequired();

            entity.HasIndex(p => p.Slug)
                .IsUnique();
        });

        // Tag configuration
        modelBuilder.Entity<Tag>(entity =>
        {
            entity.HasKey(t => t.Id);

            entity.Property(t => t.Name)
                .IsRequired()
                .HasMaxLength(TagRules.NameMaxLength);

            entity.Property(t => t.Slug)
                .IsRequired()
                .HasMaxLength(TagRules.SlugMaxLength);

            entity.HasIndex(t => t.Name)
                .IsUnique();

            entity.HasIndex(t => t.Slug)
                .IsUnique();
        });

        // PostTag (join table) configuration
        modelBuilder.Entity<PostTag>(entity =>
        {
            entity.HasKey(pt => new { pt.PostId, pt.TagId });

            entity.HasOne(pt => pt.Post)
                .WithMany(p => p.PostTags)
                .HasForeignKey(pt => pt.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(pt => pt.Tag)
                .WithMany(t => t.PostTags)
                .HasForeignKey(pt => pt.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
