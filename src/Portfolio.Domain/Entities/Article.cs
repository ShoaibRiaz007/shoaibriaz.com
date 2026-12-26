using Portfolio.Domain.Abstractions;

namespace Portfolio.Domain.Entities;

/// <summary>A technical article, written in the site's light markup (RichText) and edited in the admin.</summary>
public class Article : IOrderedContent
{
    public int Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string TechStack { get; set; } = string.Empty;

    /// <summary>A pillar is the main guide of a topic; other articles can belong to it through <see cref="PillarSlug"/>.</summary>
    public bool IsPillar { get; set; }
    /// <summary>Slug of the pillar this article belongs to; empty for a standalone article (and for a pillar).</summary>
    public string PillarSlug { get; set; } = string.Empty;
    public DateOnly PublishedDate { get; set; }
    public string TargetKeyword { get; set; } = string.Empty;
    /// <summary>Key takeaways, one per line.</summary>
    public string Highlights { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsPublished { get; set; } = true;

    private const int WordsPerMinute = 200;

    /// <summary>Worked out from the text, so it can't drift from what the article says. Not stored.</summary>
    public string ReadingTime
    {
        get
        {
            var words = Body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
            return $"{Math.Max(1, (int)Math.Round(words / (double)WordsPerMinute, MidpointRounding.AwayFromZero))} min read";
        }
    }
}
