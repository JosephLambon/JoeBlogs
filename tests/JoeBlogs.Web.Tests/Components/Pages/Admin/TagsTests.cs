using Bunit;
using FluentAssertions;
using JoeBlogs.Application.Interfaces;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Application.Services;
using JoeBlogs.Web.Components.Pages.Admin;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

public class TagsTests : BunitContext
{
    private readonly Mock<ITagRepository> _tagRepoMock;

    public TagsTests()
    {
        _tagRepoMock = new Mock<ITagRepository>();

        Services.AddScoped<ITagService>(_ => new TagService(_tagRepoMock.Object));

        var authContext = this.AddAuthorization();
        authContext.SetAuthorized("admin@example.com");
    }

    [Fact]
    public void Tags_renders_heading()
    {
        SetupTagsWithCounts();

        var cut = Render<Tags>();

        cut.Find("h1").TextContent.Should().Be("Tags");
    }

    [Fact]
    public void Tags_renders_empty_state_when_no_tags()
    {
        SetupTagsWithCounts();

        var cut = Render<Tags>();

        cut.Markup.Should().Contain("No tags yet");
    }

    [Fact]
    public void Tags_renders_each_tag_name_slug_and_count()
    {
        SetupTagsWithCounts(
            (new Tag { Id = 1, Name = "alpha", Slug = "alpha" }, 3),
            (new Tag { Id = 2, Name = "beta", Slug = "beta" }, 0));

        var cut = Render<Tags>();

        cut.Markup.Should().Contain("alpha");
        cut.Markup.Should().Contain("beta");
        cut.Markup.Should().Contain(">3<");
        cut.Markup.Should().Contain(">0<");
    }

    [Fact]
    public void Tags_renders_a_delete_button_per_tag()
    {
        SetupTagsWithCounts(
            (new Tag { Id = 1, Name = "alpha", Slug = "alpha" }, 0),
            (new Tag { Id = 2, Name = "beta", Slug = "beta" }, 0));

        var cut = Render<Tags>();

        cut.FindAll("button.jb-admin-delete").Should().HaveCount(2);
    }

    [Fact]
    public void Clicking_delete_shows_confirmation_for_that_row()
    {
        SetupTagsWithCounts(
            (new Tag { Id = 1, Name = "alpha", Slug = "alpha" }, 0));

        var cut = Render<Tags>();
        cut.Find("button.jb-admin-delete").Click();

        cut.Markup.Should().Contain("Delete this tag?");
        cut.Find("button.jb-admin-delete-confirm").Should().NotBeNull();
        cut.Find("button.jb-admin-delete-cancel").Should().NotBeNull();
    }

    [Fact]
    public void Cancelling_delete_hides_the_confirmation()
    {
        SetupTagsWithCounts(
            (new Tag { Id = 1, Name = "alpha", Slug = "alpha" }, 0));

        var cut = Render<Tags>();
        cut.Find("button.jb-admin-delete").Click();
        cut.Find("button.jb-admin-delete-cancel").Click();

        cut.Markup.Should().NotContain("Delete this tag?");
        cut.FindAll("button.jb-admin-delete-confirm").Should().BeEmpty();
    }

    [Fact]
    public void Confirming_delete_calls_the_service_and_removes_the_row()
    {
        var tag = new Tag { Id = 1, Name = "doomed", Slug = "doomed" };
        _tagRepoMock.SetupSequence(r => r.GetAllWithPublishedPostCountAsync())
            .ReturnsAsync(new List<(Tag, int)> { (tag, 0) })
            .ReturnsAsync(new List<(Tag, int)>());
        _tagRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(tag);
        _tagRepoMock.Setup(r => r.DeleteAsync(tag)).Returns(Task.CompletedTask);

        var cut = Render<Tags>();
        cut.Find("button.jb-admin-delete").Click();
        cut.Find("button.jb-admin-delete-confirm").Click();

        _tagRepoMock.Verify(r => r.DeleteAsync(tag), Times.Once);
        cut.Markup.Should().NotContain(">doomed<");
        cut.Markup.Should().Contain("No tags yet");
    }

    [Fact]
    public void Submitting_create_form_with_valid_name_calls_service_and_reloads()
    {
        var existing = new Tag { Id = 1, Name = "alpha", Slug = "alpha" };
        var created = new Tag { Id = 2, Name = "beta", Slug = "beta" };

        _tagRepoMock.SetupSequence(r => r.GetAllWithPublishedPostCountAsync())
            .ReturnsAsync(new List<(Tag, int)> { (existing, 0) })
            .ReturnsAsync(new List<(Tag, int)> { (existing, 0), (created, 0) });
        _tagRepoMock.Setup(r => r.GetByNameAsync("beta")).ReturnsAsync((Tag?)null);
        _tagRepoMock.Setup(r => r.AddAsync(It.IsAny<Tag>())).ReturnsAsync(created);

        var cut = Render<Tags>();
        cut.Find("#tag-name").Change("beta");
        cut.Find("form").Submit();

        _tagRepoMock.Verify(r => r.AddAsync(It.Is<Tag>(t => t.Name == "beta" && t.Slug == "beta")), Times.Once);
        cut.Markup.Should().Contain("beta");
    }

    [Fact]
    public void Submitting_create_form_with_empty_name_shows_validation_and_does_not_call_service()
    {
        SetupTagsWithCounts();

        var cut = Render<Tags>();
        cut.Find("form").Submit();

        _tagRepoMock.Verify(r => r.AddAsync(It.IsAny<Tag>()), Times.Never);
        cut.FindAll(".jb-admin-tag-error").Should().NotBeEmpty();
    }

    [Fact]
    public void Submitting_create_form_with_duplicate_name_shows_error_message()
    {
        var existing = new Tag { Id = 1, Name = "alpha", Slug = "alpha" };
        _tagRepoMock.Setup(r => r.GetAllWithPublishedPostCountAsync())
            .ReturnsAsync(new List<(Tag, int)> { (existing, 0) });
        _tagRepoMock.Setup(r => r.GetByNameAsync("alpha")).ReturnsAsync(existing);

        var cut = Render<Tags>();
        cut.Find("#tag-name").Change("alpha");
        cut.Find("form").Submit();

        _tagRepoMock.Verify(r => r.AddAsync(It.IsAny<Tag>()), Times.Never);
        cut.Markup.Should().Contain("already exists");
    }

    [Fact]
    public void Tags_links_back_to_admin_dashboard()
    {
        SetupTagsWithCounts();

        var cut = Render<Tags>();

        var dashboardLink = cut.FindAll("a")
            .FirstOrDefault(a => a.GetAttribute("href") == "/admin/dashboard");
        dashboardLink.Should().NotBeNull();
    }

    private void SetupTagsWithCounts(params (Tag Tag, int Count)[] tags)
    {
        _tagRepoMock.Setup(r => r.GetAllWithPublishedPostCountAsync())
            .ReturnsAsync(tags.Select(t => (t.Tag, t.Count)).ToList());
    }
}
