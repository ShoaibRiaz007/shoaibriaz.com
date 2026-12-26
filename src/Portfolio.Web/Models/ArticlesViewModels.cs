using Portfolio.Domain.Entities;

namespace Portfolio.Models;

public record ArticlesViewModel : IPublicPage
{
    public required Bio Bio { get; init; }
    /// <summary>The first live pillar, if there is one.</summary>
    public Article? PillarArticle { get; init; }
    /// <summary>Articles that belong to that pillar.</summary>
    public required IReadOnlyList<Article> ClusterArticles { get; init; }
    /// <summary>Everything else: standalone articles, further pillars and their articles.</summary>
    public required IReadOnlyList<Article> OtherArticles { get; init; }
    public required PageMeta Meta { get; init; }
    public PersonFacts? Person { get; init; }
}

/// <summary>How a list of articles relates to its pillars.</summary>
public static class ArticleTopics
{
    /// <summary>The pillar an article belongs to; null for a pillar, a standalone article, or when its pillar is
    /// hidden or gone.</summary>
    public static Article? PillarOf(Article article, IReadOnlyList<Article> all)
        => article.IsPillar || article.PillarSlug.Length == 0
            ? null
            : all.FirstOrDefault(a => a.IsPillar && a.Slug == article.PillarSlug);

    /// <summary>What to read next, in list order: articles of the same topic first, then the rest. The article itself
    /// and its pillar (linked separately) are left out.</summary>
    public static IReadOnlyList<Article> Related(Article article, IReadOnlyList<Article> all, int count)
    {
        var pillar = PillarOf(article, all);
        var topic = article.IsPillar ? article.Slug : pillar?.Slug;
        return all.Where(a => a.Slug != article.Slug && a.Slug != pillar?.Slug)
            .OrderByDescending(a => topic is not null && a.PillarSlug == topic)
            .Take(count).ToList();
    }

    /// <summary>The home page's pick: the first pillar, then the first others in list order.</summary>
    public static IReadOnlyList<Article> Featured(IReadOnlyList<Article> all, int others)
    {
        var pillar = all.FirstOrDefault(a => a.IsPillar);
        return (pillar is null ? [] : new[] { pillar }).Concat(all.Where(a => !a.IsPillar).Take(others)).ToList();
    }
}

public record ArticleDetailViewModel : IPublicPage
{
    public required Bio Bio { get; init; }
    public required Article Article { get; init; }
    public Article? PillarArticle { get; init; }
    public required IReadOnlyList<Article> RelatedArticles { get; init; }
    public required IReadOnlyList<RichText.Block> Blocks { get; init; }
    public required PageMeta Meta { get; init; }
    public PersonFacts? Person { get; init; }
}
