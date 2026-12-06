using Bunit;
using FluentAssertions;
using JoeBlogs.Application;
using JoeBlogs.Application.DTOs;
using JoeBlogs.Web.Components.Pages.Admin;
using Moq;

namespace JoeBlogs.Web.Tests.Components.Pages.Admin;

public class TagsTests : AdminPageTestContext
{
    private void SetupTags(params TagDto[] tags) =>
        TagService.Setup(s => s.GetAllTagsWithCountsAsync()).ReturnsAsync(tags);

    [Fact]
    public void Tags_renders_heading_and_empty_state()
    {
        SetupTags();

        var cut = Render<Tags>();

        cut.Find("h1").TextContent.Should().Be("Tags");
        cut.Markup.Should().Contain("No tags yet");
    }

    [Fact]
    public void Tags_renders_each_tag_name_slug_and_count()
    {
        SetupTags(new TagDto { Id = 1, Name = "alpha", Slug = "alpha", PostCount = 3 },
                  new TagDto { Id = 2, Name = "beta", Slug = "beta", PostCount = 0 });

        var cut = Render<Tags>();

        cut.Markup.Should().Contain("alpha").And.Contain("beta").And.Contain(">3<").And.Contain(">0<");
        cut.FindAll("button.jb-admin-delete").Should().HaveCount(2);
    }

    [Fact]
    public void Clicking_delete_then_cancel_toggles_confirmation()
    {
        SetupTags(new TagDto { Id = 1, Name = "alpha", Slug = "alpha" });

        var cut = Render<Tags>();
        cut.Find("button.jb-admin-delete").Click();
        cut.FindAll("button.jb-admin-delete-confirm").Should().ContainSingle();

        cut.Find("button.jb-admin-delete-cancel").Click();
        cut.FindAll("button.jb-admin-delete-confirm").Should().BeEmpty();
    }

    [Fact]
    public void Confirming_delete_calls_the_service_and_reloads()
    {
        SetupTags(new TagDto { Id = 1, Name = "alpha", Slug = "alpha" });
        TagService.Setup(s => s.DeleteTagAsync(1)).ReturnsAsync(true).Callback(() => SetupTags());

        var cut = Render<Tags>();
        cut.Find("button.jb-admin-delete").Click();
        cut.Find("button.jb-admin-delete-confirm").Click();

        TagService.Verify(s => s.DeleteTagAsync(1), Times.Once);
        cut.Markup.Should().Contain("No tags yet");
    }

    [Fact]
    public void Submitting_valid_name_calls_service_reloads_and_clears_input()
    {
        SetupTags();
        TagService.Setup(s => s.CreateTagAsync(It.IsAny<CreateTagDto>()))
            .ReturnsAsync(ServiceResult<TagDto>.Success(new TagDto { Id = 1, Name = "New", Slug = "new" }));

        var cut = Render<Tags>();
        cut.Find("#tag-name").Change("New");
        cut.Find("form").Submit();

        TagService.Verify(s => s.CreateTagAsync(It.Is<CreateTagDto>(d => d.Name == "New")), Times.Once);
        TagService.Verify(s => s.GetAllTagsWithCountsAsync(), Times.Exactly(2));
        cut.Find("#tag-name").GetAttribute("value").Should().BeNullOrEmpty();
    }

    [Fact]
    public void Submitting_empty_name_shows_validation_and_does_not_call_service()
    {
        SetupTags();

        var cut = Render<Tags>();
        cut.Find("form").Submit();

        cut.Find(".jb-admin-tag-error").TextContent.Should().Contain("Name is required.");
        TagService.Verify(s => s.CreateTagAsync(It.IsAny<CreateTagDto>()), Times.Never);
    }

    [Fact]
    public void Duplicate_name_shows_the_services_friendly_message_inline()
    {
        SetupTags();
        TagService.Setup(s => s.CreateTagAsync(It.IsAny<CreateTagDto>()))
            .ReturnsAsync(Invalid<TagDto>("Name", "A tag with this name already exists."));

        var cut = Render<Tags>();
        cut.Find("#tag-name").Change("C#");
        cut.Find("form").Submit();

        cut.Find(".jb-admin-tag-error").TextContent.Should().Contain("A tag with this name already exists.");
    }

    [Fact]
    public void Unexpected_failure_shows_generic_message_instead_of_crashing()
    {
        SetupTags();
        TagService.Setup(s => s.CreateTagAsync(It.IsAny<CreateTagDto>()))
            .ThrowsAsync(new Exception("23505: duplicate key value violates unique constraint"));

        var cut = Render<Tags>();
        cut.Find("#tag-name").Change("Clash");
        cut.Find("form").Submit();

        cut.Markup.Should().Contain("Could not create the tag. Please try again.");
        cut.Markup.Should().NotContain("23505");
    }

    [Fact]
    public void Tags_links_back_to_admin_dashboard()
    {
        SetupTags();

        Render<Tags>().FindAll("a").Should().Contain(a => a.GetAttribute("href") == "/admin/dashboard");
    }

    [Fact]
    public void Failed_delete_shows_generic_message()
    {
        SetupTags(new TagDto { Id = 1, Name = "alpha", Slug = "alpha" });
        TagService.Setup(s => s.DeleteTagAsync(1)).ThrowsAsync(new InvalidOperationException("db host secret-detail"));

        var cut = Render<Tags>();
        cut.Find("button.jb-admin-delete").Click();
        cut.Find("button.jb-admin-delete-confirm").Click();

        cut.Markup.Should().Contain("Could not delete");
        cut.Markup.Should().NotContain("secret-detail");
    }
}
