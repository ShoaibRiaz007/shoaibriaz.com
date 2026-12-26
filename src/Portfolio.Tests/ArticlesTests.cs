using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Configuration;
using Portfolio.Application.Abstractions;
using Portfolio.Application.Facades;
using Portfolio.Application.Models;
using Portfolio.Caching;
using Portfolio.Controllers;
using Portfolio.Domain.Entities;
using Portfolio.Infrastructure.Persistence;
using Portfolio.Infrastructure.Security;
using Portfolio.Models;
using Portfolio.Tests.Fakes;
using Xunit;

namespace Portfolio.Tests;

/// <summary>Articles: the seeded set, the public pages, and writing them in the admin.</summary>
public class ArticlesTests
{
    private readonly FakeRepository<Article> _articles = new();

    private void Seed()
    {
        var id = 1;
        foreach (var a in ArticleSeedData.All()) { a.Id = id++; _articles.Items.Add(a); }
    }

    private HomeController Public()
    {
        var bios = new FakeRepository<Bio>();
        bios.Items.Add(new Bio { FullName = "Shoaib Riaz", Website = "https://www.shoaibriaz.com" });
        var content = new PublicContentFacade(
            bios, new FakeRepository<Service>(), new FakeRepository<Experience>(), new FakeRepository<Project>(),
            new FakeRepository<Skill>(), new FakeRepository<Testimonial>(), new FakeRepository<Education>(),
            new FakeRepository<Certification>(), new FakeRepository<ProjectMedia>(), _articles);
        var pages = new SitePageFacade(new FakeRepository<SitePage>(), new FakeClock(DateTimeOffset.UtcNow));
        return new HomeController(content, new NotFoundCache(), new ConfigurationBuilder().Build(), pages)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
    }

    private AdminContentFacade Facade() => new(
        new FakeRepository<Bio>(), new FakeRepository<Service>(), new FakeRepository<Experience>(), new FakeRepository<Project>(),
        new FakeRepository<Skill>(), new FakeRepository<Testimonial>(), new FakeRepository<Education>(),
        new FakeRepository<Certification>(), new FakeRepository<ProjectMedia>(), _articles, new FakeRepository<AdminUser>(),
        new PasswordHasher(), new FakeFileStorage(), new FakeUnitOfWork());

    private AdminController Admin()
    {
        var http = new DefaultHttpContext();
        return new AdminController(Facade(), new NullOutputCacheStore(), new NotFoundCache())
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new NullTempDataProvider()),
        };
    }

    private static T Model<T>(IActionResult result) => Assert.IsType<T>(Assert.IsType<ViewResult>(result).Model);

    // ---- Seeded set ----

    [Fact]
    public void Seed_IsCompleteAndUnambiguous()
    {
        var all = ArticleSeedData.All();
        var pillar = Assert.Single(all, a => a.IsPillar);
        Assert.Equal(ArticleSeedData.PillarSlug, pillar.Slug);
        Assert.Equal(3, all.Count(a => a.PillarSlug == pillar.Slug));
        Assert.Equal(all.Count, all.Select(a => a.Slug).Distinct().Count());
        Assert.Equal(all.Count, all.Select(a => a.TargetKeyword).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(Enumerable.Range(1, all.Count), all.Select(a => a.SortOrder));
        Assert.All(all, a =>
        {
            Assert.Equal(Portfolio.Domain.Services.SlugGenerator.Generate(a.Slug), a.Slug);
            Assert.All(new[] { a.Title, a.Summary, a.Category, a.Highlights, a.Body, a.TargetKeyword }, t => Assert.NotEmpty(t));
            Assert.InRange(a.Body.Length, 1, AdminContentFacade.MaxArticleBodyLength);
            Assert.InRange(a.Summary.Length, 1, 500);
        });
    }

    [Fact]
    public void Seed_LinksBetweenArticlesResolve()
    {
        var all = ArticleSeedData.All();
        var linked = all.SelectMany(a => System.Text.RegularExpressions.Regex.Matches(a.Body, @"\(/article/([^)]+)\)").Select(m => m.Groups[1].Value));
        Assert.All(linked, slug => Assert.Contains(all, a => a.Slug == slug && a.IsPublished));
    }

    /// <summary>The migration adds to live databases exactly what a new database is seeded with.</summary>
    [Fact]
    public void HostingArticle_EndsWithTheSameSectionInBothPlaces()
        => Assert.EndsWith("\n\n" + Infrastructure.Persistence.Migrations.LinkRepositoryInHostingArticle.Section.ReplaceLineEndings("\n"),
            ArticleSeedData.All().Single(a => a.Slug == "aspnet-core-free-hosting-render-neon").Body.ReplaceLineEndings("\n"));

    [Fact]
    public void Seed_CodeBlocks_HaveNoStrayIndentation()
    {
        foreach (var block in ArticleSeedData.All().SelectMany(a => RichText.Parse(a.Body)).OfType<RichText.CodeBlock>())
            Assert.Contains(block.Code.Split('\n'), l => l.Length > 0 && !char.IsWhiteSpace(l[0]));
    }

    [Theory]
    [InlineData("", "1 min read")]
    [InlineData("one two three", "1 min read")]
    public void ReadingTime_IsAtLeastAMinute(string body, string expected)
        => Assert.Equal(expected, new Article { Body = body }.ReadingTime);

    [Fact]
    public void ReadingTime_FollowsTheText()
        => Assert.Equal("5 min read", new Article { Body = string.Join('\n', Enumerable.Repeat("word", 1000)) }.ReadingTime);

    // ---- Public pages ----

    [Fact]
    public async Task Home_ShowsThePillarAndTheFirstThree_AndCountsAllLiveOnes()
    {
        Seed();
        var model = Model<HomeViewModel>(await Public().Index(default));
        Assert.Equal(_articles.Items.Take(4).Select(a => a.Slug), model.Articles.Select(a => a.Slug));
        Assert.Equal(_articles.Items.Count(a => a.IsPublished), model.TotalArticles);
    }

    [Fact]
    public async Task Hub_ListsEveryLiveArticleOnce()
    {
        Seed();
        var model = Model<ArticlesViewModel>(await Public().Articles(default));
        var shown = model.ClusterArticles.Concat(model.OtherArticles).Append(model.PillarArticle!).Select(a => a.Slug).Order();
        Assert.Equal(_articles.Items.Where(a => a.IsPublished).Select(a => a.Slug).Order(), shown);
        Assert.All(model.ClusterArticles, a => Assert.Equal(model.PillarArticle!.Slug, a.PillarSlug));
    }

    [Fact]
    public async Task Hub_WorksWithoutAPillar_AndWithoutArticles()
    {
        Assert.Null(Model<ArticlesViewModel>(await Public().Articles(default)).PillarArticle);
        _articles.Items.Add(new Article { Id = 1, Slug = "a", Title = "A", PillarSlug = "gone" });
        var model = Model<ArticlesViewModel>(await Public().Articles(default));
        Assert.Null(model.PillarArticle);
        Assert.Single(model.OtherArticles);
    }

    [Fact]
    public async Task Article_PrefersItsTopic_AndTruncatesTheDescription()
    {
        Seed();
        var model = Model<ArticleDetailViewModel>(await Public().Article(ArticleSeedData.ClusterIpc.Slug.ToUpperInvariant(), default));
        Assert.Equal(ArticleSeedData.PillarSlug, model.PillarArticle!.Slug);
        Assert.Equal(new[] { ArticleSeedData.ClusterUnity.Slug, ArticleSeedData.ClusterOffice.Slug },
            model.RelatedArticles.Take(2).Select(a => a.Slug));
        Assert.DoesNotContain(model.RelatedArticles, a => a.IsPillar || a.Slug == model.Article.Slug);
        Assert.InRange(model.Meta.Description.Length, 1, PublicSite.DescriptionMax);
    }

    [Fact]
    public async Task StandaloneArticle_HasNoPillar()
    {
        Seed();
        Assert.Null(Model<ArticleDetailViewModel>(await Public().Article(ArticleSeedData.Island.Slug, default)).PillarArticle);
    }

    [Fact]
    public async Task HiddenArticle_IsNotFound_AndNotInTheSitemap()
    {
        Seed();
        var hidden = _articles.Items.First(a => !a.IsPublished).Slug;
        var c = Public();
        Assert.Equal("NotFound", Assert.IsType<ViewResult>(await c.Article(hidden, default)).ViewName);
        Assert.Equal(404, c.Response.StatusCode);
        var sitemap = Assert.IsType<ContentResult>(await Public().Sitemap(default)).Content!;
        Assert.DoesNotContain(hidden, sitemap);
        Assert.Contains($"/article/{ArticleSeedData.Island.Slug}<", sitemap);
    }

    // ---- Admin ----

    [Fact]
    public async Task Save_New_MakesTheSlug_AppendsIt_AndStoresOneKindOfLineBreak()
    {
        Seed();
        var result = await Admin().EditArticle(new Article { Title = "Hello, World!", Summary = "One.\r\nTwo.", Body = "a\r\nb\r\n" }, default);
        Assert.Equal("List", Assert.IsType<RedirectToActionResult>(result).ActionName);
        var saved = _articles.Items.Last();
        Assert.Equal(("hello-world", "One.\nTwo.", "a\nb", _articles.Items.Count), (saved.Slug, saved.Summary, saved.Body, saved.SortOrder));
    }

    [Fact]
    public async Task Save_CleansATypedSlug_AndKeepsItUnique()
    {
        _articles.Items.Add(new Article { Id = 1, Slug = "my-post" });
        await Facade().SaveArticleAsync(new Article { Title = "T", Slug = " My Post/ ", Body = "x" });
        Assert.Equal("my-post-2", _articles.Items.Last().Slug);
    }

    [Fact]
    public async Task Save_Existing_KeepsPositionAndVisibility()
    {
        _articles.Items.Add(new Article { Id = 1, Slug = "a", Title = "Old", Body = "x", SortOrder = 7, IsPublished = false });
        await Facade().SaveArticleAsync(new Article { Id = 1, Slug = "a", Title = "New", Body = "y" });
        var a = _articles.Items.Single();
        Assert.Equal(("New", "y", 7, false), (a.Title, a.Body, a.SortOrder, a.IsPublished));
    }

    [Fact]
    public async Task RenamingAPillar_CarriesItsArticlesAlong()
    {
        _articles.Items.Add(new Article { Id = 1, Slug = "guide", Title = "G", Body = "x", IsPillar = true });
        _articles.Items.Add(new Article { Id = 2, Slug = "part", PillarSlug = "guide" });
        _articles.Items.Add(new Article { Id = 3, Slug = "alone" });
        await Facade().SaveArticleAsync(new Article { Id = 1, Slug = "handbook", Title = "G", Body = "x", IsPillar = true, PillarSlug = "guide" });
        Assert.Equal(new[] { "", "handbook", "" }, _articles.Items.Select(a => a.PillarSlug));
    }

    [Theory]
    [InlineData("", "Short.", "text", nameof(Article.Title))]
    [InlineData("Title", " ", "text", nameof(Article.Summary))]
    [InlineData("Title", "Short.", " ", nameof(Article.Body))]
    public async Task Save_WithoutARequiredField_ShowsTheFormAgain(string title, string summary, string body, string field)
    {
        var c = Admin();
        Assert.IsType<ViewResult>(await c.EditArticle(new Article { Title = title, Summary = summary, Body = body }, default));
        Assert.True(c.ModelState.ContainsKey(field));
        Assert.Empty(_articles.Items);
    }

    [Fact]
    public async Task Save_TooLong_ShowsTheFormAgain_CountingLineBreaksOnce()
    {
        var c = Admin();
        Assert.IsType<ViewResult>(await c.EditArticle(new Article { Title = "T", Summary = "S", Body = new string('x', AdminContentFacade.MaxArticleBodyLength + 1) }, default));
        var fits = "x" + string.Concat(Enumerable.Repeat("\r\n", AdminContentFacade.MaxArticleBodyLength - 2)) + "x";
        Assert.IsType<RedirectToActionResult>(await Admin().EditArticle(new Article { Title = "T", Summary = "S", Body = fits }, default));
    }

    [Fact]
    public async Task HideReorderAndDelete_WorkLikeOtherLists()
    {
        _articles.Items.Add(new Article { Id = 1, Slug = "a", SortOrder = 1 });
        _articles.Items.Add(new Article { Id = 2, Slug = "b", SortOrder = 2 });
        await Admin().Reorder(ContentKind.Articles, [2, 1], default);
        await Admin().SetPublished(ContentKind.Articles, 1, false, default);
        Assert.Equal((2, false), (_articles.Items[0].SortOrder, _articles.Items[0].IsPublished));
        await Admin().DeleteArticle(1, default);
        Assert.Equal(2, Assert.Single(_articles.Items).Id);
    }
}
