using System.Text.RegularExpressions;

namespace JoeBlogs.Domain.Rules;

public static class Slug
{
    // e.g 'C# Tips & Tricks' -> 'c-tips-tricks'
    public static string GenerateSlug(string title)
    {
        var slug = title.ToLowerInvariant();                // Lowercase
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");    // Remove non-alphanumeric chars 
        slug = Regex.Replace(slug, @"\s+", "-");            // Replace spaces with hyphens
        slug = Regex.Replace(slug, @"-+", "-");             // Collapse consecutive hyphens
        slug = slug.Trim('-');                              // Trim leading/trailing hyphens
        return slug;
    }
}