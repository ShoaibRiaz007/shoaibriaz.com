using System.Diagnostics;
using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Portfolio.Caching;
using Portfolio.Application.Abstractions;
using Portfolio.Application.Facades;
using Portfolio.Domain.Services;
using Portfolio.Hosting;
using Portfolio.Models;
using Portfolio.Previews;

namespace Portfolio.Controllers;

public class HomeController : Controller
{
    /// <summary>Articles on the home page besides the pillar.</summary>
    private const int HomeArticles = 3;
    private const int RelatedArticles = 3;

    /// <summary>Project addresses that changed, old to new, so links and search results keep working.</summary>
    private static readonly Dictionary<string, string> RenamedProjects = new(StringComparer.OrdinalIgnoreCase)
    {
        ["allie-the-ellie"] = "ellie-the-ellie",
    };

    private readonly IPublicContentFacade _content;
    private readonly NotFoundCache _notFound;
    private readonly IConfiguration _config;
    private readonly ISitePageFacade _pages;

    public HomeController(IPublicContentFacade content, NotFoundCache notFound, IConfiguration config, ISitePageFacade pages)
    {
        _content = content; _notFound = notFound; _config = config; _pages = pages;
    }

    [OutputCache(PolicyName = "public-content")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var data = await _content.GetHomeAsync(PublicContentFacade.HomeFeaturedProjects, ct);
        var name = data.Bio.FullName;
        return View(new HomeViewModel
        {
            Bio = data.Bio,
            Services = data.Services.ToList(),
            ExperienceGroups = ExperienceGrouping.GroupConsecutive(data.Experiences),
            Projects = data.ProminentProjects.ToList(),
            Skills = data.Skills.ToList(),
            Testimonials = data.Testimonials.ToList(),
            Educations = data.Educations.ToList(),
            Certifications = data.Certifications.ToList(),
            Articles = ArticleTopics.Featured(data.Articles, HomeArticles),
            TotalArticles = data.Articles.Count,
            TotalProjects = data.TotalProjects,
            Person = PersonFacts.From(data.Experiences, data.Skills, data.Educations),
            Meta = new PageMeta(
                !string.IsNullOrWhiteSpace(data.Bio.SearchTitle) ? data.Bio.SearchTitle
                    : string.IsNullOrWhiteSpace(data.Bio.Headline) ? name : $"{name} — {data.Bio.Headline}",
                string.IsNullOrWhiteSpace(data.Bio.SearchDescription) ? PublicSite.Describe(data.Bio) : data.Bio.SearchDescription,
                "/", Type: "profile"),
        });
    }

    [HttpGet("/projects")]
    [OutputCache(PolicyName = "public-content")]
    public async Task<IActionResult> Projects(string? area, CancellationToken ct)
    {
        var data = await _content.GetProjectsAsync(ct);
        return View(new ProjectsViewModel
        {
            Projects = data.Projects.ToList(),
            Categories = data.Categories.ToList(),
            Area = PublicSite.AreaFromSlug(area),
            Bio = data.Bio,
            Meta = new PageMeta(
                $"Work — {data.Bio.FullName}",
                PublicSite.Truncate($"Selected work by {data.Bio.FullName}"
                    + (PublicSite.Place(data.Bio.Location) is { } place ? $" ({place})" : "")
                    + ": AI/LLM features, .NET backends and desktop add-ins, and Unity/XR products.", PublicSite.DescriptionMax),
                "/projects"),
        });
    }

    [HttpGet("/project/{slug}")]
    [OutputCache(PolicyName = "public-content")]
    public async Task<IActionResult> Project(string slug, CancellationToken ct)
    {
        var detail = await _content.GetProjectDetailAsync(slug, ct);
        if (detail is null)
            return RenamedProjects.TryGetValue(slug, out var renamed) ? RedirectPermanent($"/project/{renamed}") : await NotFoundPageAsync(ct);

        var p = detail.Project;
        // Prev/next follow the same admin order as the projects page.
        var (previous, next) = PublicSite.Neighbours(detail.Projects, p.Slug);
        // The share preview uses the same cover as the page and the project card (none: an image with the title).
        var cover = string.IsNullOrWhiteSpace(p.ImageUrl) ? PublicSite.PreviewPath("project", p.Slug) : p.ImageUrl;
        return View(new ProjectDetailViewModel
        {
            Project = p,
            Media = detail.Media.ToList(),
            More = detail.More.ToList(),
            Previous = previous,
            Next = next,
            Bio = detail.Bio,
            Meta = new PageMeta(
                $"{p.Title} — {detail.Bio.FullName}",
                PublicSite.Truncate(string.IsNullOrWhiteSpace(p.Summary) ? p.Description : p.Summary, 160),
                $"/project/{p.Slug}", cover, "article"),
        });
    }

    /// <summary>"/projects/{slug}" is an easy guess for a case study; send it to the canonical URL.</summary>
    [HttpGet("/projects/{slug}")]
    public IActionResult ProjectAlias(string slug) => RedirectPermanent($"/project/{Uri.EscapeDataString(slug)}");

    [HttpGet("/cv")]
    [OutputCache(PolicyName = "public-content")]
    public async Task<IActionResult> Cv(CancellationToken ct)
    {
        var site = await _content.GetSiteAsync(ct);
        return View(new CvViewModel
        {
            Site = site,
            ExperienceGroups = ExperienceGrouping.GroupConsecutive(site.Experiences),
            Person = PersonFacts.From(site.Experiences, site.Skills, site.Educations),
            Meta = new PageMeta($"CV — {site.Bio.FullName}", PublicSite.Describe(site.Bio), "/cv"),
        });
    }

    [HttpGet("/privacy")]
    [OutputCache(PolicyName = "public-content")]
    public async Task<IActionResult> Privacy(CancellationToken ct)
    {
        var bio = await _content.GetBioAsync(ct);
        var saved = await _pages.GetAsync(SitePages.Privacy, ct);
        var values = DefaultPages.PrivacyValues(bio, TelemetryRetentionService.RetentionDays(_config));
        var (title, body) = DefaultPages.Privacy(saved);
        return View(new PrivacyViewModel
        {
            Bio = bio,
            Title = title,
            Blocks = RichText.Parse(body, values),
            UpdatedAt = saved?.UpdatedAt,
            Meta = new PageMeta($"Privacy — {bio.FullName}",
                $"The privacy policy for {bio.FullName}'s site: what it records about visits and how long it keeps it.",
                "/privacy"),
        });
    }

    /// <summary>Target of the status-code re-execute for unmatched public URLs. Any method: re-execution keeps
    /// the original one, and a POST to a missing URL must still get this page rather than a 405.</summary>
    [Route("/not-found")]
    public Task<IActionResult> NotFoundPage(CancellationToken ct) => NotFoundPageAsync(ct);

    private async Task<IActionResult> NotFoundPageAsync(CancellationToken ct)
    {
        var data = await _notFound.GetAsync(token => _content.GetNotFoundAsync(3, token), ct);
        var bio = data.Bio;
        var requested = HttpContext.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath ?? Request.Path.Value ?? "/";
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("NotFound", new NotFoundViewModel
        {
            Bio = bio,
            RequestedPath = requested,
            Suggestions = data.Suggestions.ToList(),
            Meta = new PageMeta($"Page not found — {bio.FullName}", "That page doesn't exist.", requested, NoIndex: true),
        });
    }

    [HttpGet("/articles")]
    [OutputCache(PolicyName = "public-content")]
    public async Task<IActionResult> Articles(CancellationToken ct)
    {
        var (articles, bio) = await _content.GetArticlesAsync(ct);
        var pillar = articles.FirstOrDefault(a => a.IsPillar);
        var cluster = articles.Where(a => pillar is not null && !a.IsPillar && a.PillarSlug == pillar.Slug).ToList();
        return View(new ArticlesViewModel
        {
            Bio = bio,
            PillarArticle = pillar,
            ClusterArticles = cluster,
            OtherArticles = articles.Where(a => a != pillar && !cluster.Contains(a)).ToList(),
            Meta = new PageMeta(
                $"Technical Articles & Architecture — {bio.FullName}",
                "Articles on .NET desktop architecture, named-pipe IPC, Office add-ins, Unity tooling, three.js and running a small site well.",
                "/articles"),
        });
    }

    [HttpGet("/article/{slug}")]
    [OutputCache(PolicyName = "public-content")]
    public async Task<IActionResult> Article(string slug, CancellationToken ct)
    {
        var (articles, bio) = await _content.GetArticlesAsync(ct);
        var article = articles.FirstOrDefault(a => a.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));
        if (article is null) return await NotFoundPageAsync(ct);

        return View(new ArticleDetailViewModel
        {
            Bio = bio,
            Article = article,
            PillarArticle = ArticleTopics.PillarOf(article, articles),
            RelatedArticles = ArticleTopics.Related(article, articles, RelatedArticles),
            Blocks = RichText.Parse(article.Body),
            Meta = new PageMeta(
                $"{article.Title} — {bio.FullName}",
                PublicSite.Truncate(article.Summary, PublicSite.DescriptionMax),
                $"/article/{article.Slug}",
                PublicSite.PreviewPath("article", article.Slug), "article"),
        });
    }

    /// <summary>The image shown when a link to an article, or to a project without a cover, is shared.</summary>
    [HttpGet("/preview/{kind:regex(^(article|project)$)}/{slug}.png"), HttpHead("/preview/{kind:regex(^(article|project)$)}/{slug}.png")]
    [OutputCache(PolicyName = "preview-image")]
    public async Task<IActionResult> Preview(string kind, string slug, CancellationToken ct)
    {
        (string Topic, string Title, Domain.Entities.Bio Bio)? page = null;
        if (kind == "article")
        {
            var (articles, bio) = await _content.GetArticlesAsync(ct);
            if (articles.FirstOrDefault(a => a.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase)) is { } a) page = (a.Category, a.Title, bio);
        }
        else
        {
            var data = await _content.GetProjectsAsync(ct);
            if (data.Projects.FirstOrDefault(p => p.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase)) is { } p) page = (p.Category, p.Title, data.Bio);
        }
        if (page is not { } found) return NotFound();

        var site = new Uri(PublicSite.Origin(found.Bio, Request)).Host;
        if (site.StartsWith("www.")) site = site[4..];
        return File(PreviewImage.Render(found.Topic, found.Title, found.Bio.FullName, site), "image/png");
    }

    [HttpGet("/sitemap.xml"), HttpHead("/sitemap.xml")]
    [OutputCache(PolicyName = "public-content")]
    public async Task<IActionResult> Sitemap(CancellationToken ct)
    {
        var data = await _content.GetProjectsAsync(ct);
        var origin = PublicSite.Origin(data.Bio, Request);
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var articlePaths = new[] { "/articles" }.Concat((await _content.GetArticlesAsync(ct)).Articles.Select(a => $"/article/{a.Slug}"));
        var paths = new[] { "/", "/projects", "/cv", "/privacy" }
            .Concat(data.Projects.Select(p => $"/project/{p.Slug}"))
            .Concat(articlePaths);
        var xml = new XElement(ns + "urlset",
            paths.Select(path => new XElement(ns + "url", new XElement(ns + "loc", PublicSite.Absolute(origin, path)))));
        return Content("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" + xml, "application/xml", Encoding.UTF8);
    }

    [HttpGet("/robots.txt"), HttpHead("/robots.txt")]
    [OutputCache(PolicyName = "public-content")]
    public async Task<IActionResult> Robots(CancellationToken ct)
    {
        var origin = PublicSite.Origin((await _content.GetProjectsAsync(ct)).Bio, Request);
        // The admin area is behind login anyway; keeping crawlers out avoids indexing the login page.
        return Content($"User-agent: *\nDisallow: /Admin\nDisallow: /Account\n\nSitemap: {origin}/sitemap.xml\n", "text/plain", Encoding.UTF8);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
