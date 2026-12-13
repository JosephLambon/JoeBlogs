using FluentAssertions;
using JoeBlogs.Application.DTOs;

namespace JoeBlogs.Application.Tests.DTOs;

public class PostInputDtoTests
{
    [Fact]
    public void Copy_keeps_every_field_and_the_runtime_type()
    {
        var form = new UpdatePostDto
        {
            Id = 4, Title = "T", Content = "C", DisplayInFull = true, IsPublished = true, TagIds = [1, 2]
        };

        var copy = form.Copy();

        copy.Should().BeOfType<UpdatePostDto>().And.BeEquivalentTo(form);
    }

    [Fact]
    public void Copy_does_not_share_the_tag_list()
    {
        var form = new CreatePostDto { TagIds = [1] };

        var copy = form.Copy();
        form.TagIds.Add(2);

        copy.TagIds.Should().Equal(1);
    }

    [Fact]
    public void NormalizedTitle_is_the_trimmed_title()
    {
        new CreatePostDto { Title = "  Hello  " }.NormalizedTitle.Should().Be("Hello");
    }
}
