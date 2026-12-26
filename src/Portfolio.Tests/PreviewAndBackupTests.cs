using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Portfolio.Application.Facades;
using Portfolio.Application.Models;
using Portfolio.Caching;
using Portfolio.Controllers;
using Portfolio.Domain.Entities;
using Portfolio.Infrastructure.Persistence;
using Portfolio.Models;
using Portfolio.Previews;
using Portfolio.Tests.Fakes;
using SkiaSharp;
using Xunit;

namespace Portfolio.Tests;

public class PreviewAndBackupTests
{
    private readonly FakeRepository<Article> _articles = new();
    private readonly FakeRepository<Project> _projects = new();

    private HomeController Site()
    {
        var bios = new FakeRepository<Bio>();
        bios.Items.Add(new Bio { FullName = "Shoaib Riaz", Website = "https://www.shoaibriaz.com" });
        var content = new PublicContentFacade(
            bios, new FakeRepository<Service>(), new FakeRepository<Experience>(), _projects,
            new FakeRepository<Skill>(), new FakeRepository<Testimonial>(), new FakeRepository<Education>(),
            new FakeRepository<Certification>(), new FakeRepository<ProjectMedia>(), _articles);
        var pages = new SitePageFacade(new FakeRepository<SitePage>(), new FakeClock(DateTimeOffset.UtcNow));
        return new HomeController(content, new NotFoundCache(), new ConfigurationBuilder().Build(), pages)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
    }

    // ---- Share images ----

    [Theory]
    [InlineData("Short")]
    [InlineData("")]
    [InlineData("Routing Diagram Connectors With A*, and Knowing When Not to Search")]
    [InlineData("Pneumonoultramicroscopicsilicovolcanoconiosis-Pneumonoultramicroscopicsilicovolcanoconiosis")]
    public void Render_MakesAPngOfTheExpectedSize(string title)
    {
        using var image = SKBitmap.Decode(PreviewImage.Render("Topic", title, "Shoaib Riaz", "shoaibriaz.com"));
        Assert.Equal((PreviewImage.Width, PreviewImage.Height), (image.Width, image.Height));
    }

    [Fact]
    public void LongTitles_ShrinkAndThenAreCut()
    {
        Assert.True(PreviewImage.FitTitle("One", 1040).Size > PreviewImage.FitTitle(string.Join(' ', Enumerable.Repeat("architecture", 9)), 1040).Size);
        var cut = PreviewImage.FitTitle(string.Join(' ', Enumerable.Repeat("architecture", 40)), 1040).Lines;
        Assert.Equal(4, cut.Count);
        Assert.EndsWith("…", cut[^1]);
    }

    [Fact]
    public void EverySeededTitle_FitsWithoutBeingCut()
        => Assert.All(ArticleSeedData.All(), a => Assert.DoesNotContain(PreviewImage.FitTitle(a.Title, 1040).Lines, l => l.EndsWith('…')));

    [Fact]
    public async Task Preview_ExistsForLivePagesOnly()
    {
        _articles.Items.Add(new Article { Id = 1, Slug = "live", Title = "Live" });
        _articles.Items.Add(new Article { Id = 2, Slug = "draft", Title = "Secret", IsPublished = false });
        _projects.Items.Add(new Project { Id = 1, Slug = "game", Title = "Game" });
        Assert.Equal("image/png", Assert.IsType<FileContentResult>(await Site().Preview("article", "LIVE", default)).ContentType);
        Assert.IsType<FileContentResult>(await Site().Preview("project", "game", default));
        Assert.IsType<NotFoundResult>(await Site().Preview("article", "draft", default));
        Assert.IsType<NotFoundResult>(await Site().Preview("project", "live", default));
    }

    [Fact]
    public async Task Pages_PointAtTheirOwnImage_AndACoverWins()
    {
        _articles.Items.Add(new Article { Id = 1, Slug = "a", Title = "A" });
        _projects.Items.Add(new Project { Id = 1, Slug = "plain", Title = "P" });
        _projects.Items.Add(new Project { Id = 2, Slug = "covered", Title = "C", ImageUrl = "https://x.dev/c.png" });
        static string? Image(IActionResult r) => Assert.IsAssignableFrom<IPublicPage>(Assert.IsType<ViewResult>(r).Model).Meta.Image;
        Assert.Equal("/preview/article/a.png", Image(await Site().Article("a", default)));
        Assert.Equal("/preview/project/plain.png", Image(await Site().Project("plain", default)));
        Assert.Equal("https://x.dev/c.png", Image(await Site().Project("covered", default)));
    }

    [Fact]
    public async Task ARenamedProject_ForwardsItsOldAddress()
    {
        _projects.Items.Add(new Project { Id = 1, Slug = "ellie-the-ellie", Title = "Ellie the Ellie" });
        var redirect = Assert.IsType<RedirectResult>(await Site().Project("Allie-the-Ellie", default));
        Assert.True(redirect.Permanent);
        Assert.Equal("/project/ellie-the-ellie", redirect.Url);
        Assert.IsType<ViewResult>(await Site().Project("ellie-the-ellie", default));
    }

    [Fact]
    public void ThePersonKeepsTheirPhoto_OnAPageWithItsOwnImage()
    {
        var bio = new Bio { FullName = "Shoaib", ProfileImageUrl = "/me.jpg" };
        var json = PublicSite.StructuredData(bio, "https://x.dev", "https://x.dev/article/a", "https://x.dev/preview/article/a.png", null, false, article: new Article { Title = "A" });
        var nodes = JsonDocument.Parse(json).RootElement.GetProperty("@graph").EnumerateArray().ToDictionary(n => n.GetProperty("@type").GetString()!);
        Assert.Equal("https://x.dev/me.jpg", nodes["Person"].GetProperty("image").GetString());
        Assert.Equal("https://x.dev/preview/article/a.png", nodes["TechArticle"].GetProperty("image").GetString());
    }

    /// <summary>A copy of this site must not start out as the owner.</summary>
    [Fact]
    public void SampleContent_NamesNobodyReal()
    {
        var all = JsonSerializer.Serialize(new object[]
        {
            SeedContent.Bio(), SeedContent.Experiences(), SeedContent.Educations(), SeedContent.Certifications(), SeedContent.Skills(),
            SeedContent.Services(), SeedContent.Testimonials(), SeedContent.Projects(), ArticleSeedData.All(),
        });
        Assert.All(new[] { "shoaib", "riaz", "lucen", "lahore", "gmail", "linkedin.com" }, n => Assert.DoesNotContain(n, all, StringComparison.OrdinalIgnoreCase));
        Assert.All(SeedContent.Testimonials(), t => Assert.False(t.IsPublished));
    }

    // ---- Backup ----

    [Fact]
    public async Task Backup_HoldsAllContent_ButNoAccounts_AndReadsBack()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        db.AdminUsers.Add(new AdminUser { Username = "owner-login", PasswordHash = "secret-hash", SecurityStamp = "secret-stamp" });
        db.Bios.Add(new Bio { FullName = "Shoaib" });
        db.Articles.Add(new Article { Slug = "draft", Title = "Zoë’s “draft”", Body = "a\nb", IsPublished = false, PublishedDate = new(2026, 12, 26) });
        var project = new Project { Slug = "p", Title = "P" };
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        db.ProjectMedia.Add(new ProjectMedia { ProjectId = project.Id, Url = "/u.png" });
        await db.SaveChangesAsync();

        var file = Assert.IsType<FileContentResult>(await new AdminController(null!, null!, null!).Backup(new EfContentBackup(db), default));
        Assert.StartsWith("portfolio-backup-", file.FileDownloadName);
        var json = System.Text.Encoding.UTF8.GetString(file.FileContents);
        Assert.DoesNotContain("secret-", json);
        Assert.DoesNotContain("owner-login", json);

        var read = JsonSerializer.Deserialize<ContentBackup>(json)!;
        var article = Assert.Single(read.Articles);
        Assert.Equal(("draft", "Zoë’s “draft”", "a\nb", false, new DateOnly(2026, 12, 26)), (article.Slug, article.Title, article.Body, article.IsPublished, article.PublishedDate));
        Assert.Equal(project.Id, Assert.Single(read.ProjectMedia).ProjectId);
        Assert.Equal("Shoaib", Assert.Single(read.Bios).FullName);
    }

    private static async Task<(SqliteConnection, AppDbContext)> OpenDbAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        return (connection, db);
    }

    private static ContentBackup Example(IReadOnlyList<Project>? projects = null, IReadOnlyList<ProjectMedia>? media = null, IReadOnlyList<Bio>? bios = null) => new(
        DateTime.UtcNow, bios ?? [new Bio { Id = 4, FullName = "Restored", Website = "javascript:alert(1)" }],
        projects ?? [new Project { Id = 9, Slug = "old", Title = "Old", ProjectUrl = "https://example.com", IsPublished = false }],
        media ?? [new ProjectMedia { Id = 3, ProjectId = 9, Url = "/u.png" }], [], [], [], [], [], [], [],
        [new SitePage { Id = 1, Slug = "privacy", UpdatedAt = DateTime.UtcNow }]);

    [Fact]
    public async Task Restore_ReplacesContent_AndKeepsAccounts()
    {
        var (connection, db) = await OpenDbAsync();
        await using var _ = connection; await using var __ = db;
        db.AdminUsers.Add(new AdminUser { Username = "owner" });
        db.Bios.Add(new Bio { FullName = "Current" });
        db.Projects.Add(new Project { Slug = "new", Title = "New" });
        db.Skills.Add(new Skill { Name = "Gone after restore" });
        await db.SaveChangesAsync();

        // Through the file, as the admin does it.
        var json = JsonSerializer.Deserialize<ContentBackup>(JsonSerializer.Serialize(Example()))!;
        Assert.Null(await new EfContentBackup(db).RestoreAsync(json));

        var bio = Assert.Single(await db.Bios.AsNoTracking().ToListAsync());
        Assert.Equal(("Restored", ""), (bio.FullName, bio.Website));       // the script address is dropped
        var project = Assert.Single(await db.Projects.AsNoTracking().ToListAsync());
        Assert.Equal((9, "old", false, "https://example.com"), (project.Id, project.Slug, project.IsPublished, project.ProjectUrl));
        Assert.Equal(9, Assert.Single(await db.ProjectMedia.AsNoTracking().ToListAsync()).ProjectId);
        Assert.Empty(await db.Skills.ToListAsync());
        Assert.Equal("owner", Assert.Single(await db.AdminUsers.ToListAsync()).Username);
    }

    public static TheoryData<string> BrokenBackups => ["no lists", "no profile", "same address twice", "same id twice", "image without its project", "missing text", "empty row"];

    [Theory, MemberData(nameof(BrokenBackups))]
    public async Task Restore_OfABrokenBackup_ChangesNothing(string broken)
    {
        var backup = broken switch
        {
            "no lists" => JsonSerializer.Deserialize<ContentBackup>("{}")!,
            "no profile" => Example(bios: []),
            "same address twice" => Example([new Project { Id = 9, Slug = "a" }, new Project { Id = 10, Slug = "a" }]),
            "same id twice" => Example([new Project { Id = 9, Slug = "a" }, new Project { Id = 9, Slug = "b" }]),
            "image without its project" => Example(media: [new ProjectMedia { Id = 1, ProjectId = 77 }]),
            "missing text" => Example([new Project { Id = 9, Slug = "a", Title = null! }]),
            _ => Example([null!]),
        };
        var (connection, db) = await OpenDbAsync();
        await using var _ = connection; await using var __ = db;
        db.Bios.Add(new Bio { FullName = "Current" });
        db.Projects.Add(new Project { Slug = "new", Title = "New" });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        Assert.NotNull(await new EfContentBackup(db).RestoreAsync(backup));

        Assert.Equal("Current", Assert.Single(await db.Bios.AsNoTracking().ToListAsync()).FullName);
        Assert.Equal("new", Assert.Single(await db.Projects.AsNoTracking().ToListAsync()).Slug);
    }

    // ---- Prepared pages ----

    [Fact]
    public async Task Warmer_RequestsEveryPage_UnderThePublicAddress()
    {
        var seen = new List<string>();
        var http = new HttpClient(new StubHandler(r =>
        {
            Assert.Equal("127.0.0.1", r.RequestUri!.Host);
            seen.Add($"{r.Headers.GetValues("X-Forwarded-Proto").Single()}://{r.Headers.Host}{r.RequestUri.PathAndQuery}");
            return r.RequestUri.AbsolutePath == "/sitemap.xml"
                ? "<urlset xmlns='http://www.sitemaps.org/schemas/sitemap/0.9'><url><loc>https://www.example.com/</loc></url><url><loc>https://www.example.com/project/a</loc></url></urlset>"
                : "ok";
        }));

        Assert.Equal(5, await CacheWarmer.WarmAsync(http, new Uri("http://127.0.0.1:8080"), default));

        Assert.Equal(["https://www.example.com/", "https://www.example.com/api/site", "https://www.example.com/project/a",
            "https://www.example.com/sitemap.xml", "https://www.example.com/robots.txt"], seen.Skip(1));
        Assert.True(CacheWarmer.Interval < CacheWarmer.PageLifetime);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, string> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => Task.FromResult(new HttpResponseMessage { Content = new StringContent(answer(request)) });
    }

    // ---- Search result text ----

    [Fact]
    public async Task HomePage_UsesTheSearchText_WhenThereIsOne()
    {
        async Task<PageMeta> Meta(Bio bio)
        {
            var bios = new FakeRepository<Bio>();
            bios.Items.Add(bio);
            var content = new PublicContentFacade(bios, new FakeRepository<Service>(), new FakeRepository<Experience>(), _projects,
                new FakeRepository<Skill>(), new FakeRepository<Testimonial>(), new FakeRepository<Education>(),
                new FakeRepository<Certification>(), new FakeRepository<ProjectMedia>(), _articles);
            var home = new HomeController(content, new NotFoundCache(), new ConfigurationBuilder().Build(), null!);
            return Assert.IsAssignableFrom<IPublicPage>(Assert.IsType<ViewResult>(await home.Index(default)).Model).Meta;
        }

        var written = await Meta(new Bio { FullName = "Jo", Headline = "Dev", SearchTitle = "Jo – Developer in Oslo", SearchDescription = "Hello." });
        Assert.Equal(("Jo – Developer in Oslo", "Hello."), (written.Title, written.Description));
        var automatic = await Meta(new Bio { FullName = "Jo", Headline = "Dev", Tagline = "I build." });
        Assert.Equal(("Jo — Dev", "Jo — I build."), (automatic.Title, automatic.Description));
    }

    /// <summary>A new content table has to be added to the backup, or named here as left out.</summary>
    [Fact]
    public void Backup_CoversEveryContentTable()
    {
        var tables = typeof(AppDbContext).GetProperties().Where(p => p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>)).Select(p => p.PropertyType.GenericTypeArguments[0]);
        var backedUp = typeof(ContentBackup).GetProperties().Where(p => p.PropertyType.IsGenericType).Select(p => p.PropertyType.GenericTypeArguments[0]);
        Assert.Equal(["AdminUser", "LoginAttempt", "PageView"], tables.Except(backedUp).Select(t => t.Name).Order());
    }

    [Fact]
    public void Backup_NeedsAnAdmin()
        => Assert.Equal("Admin", typeof(AdminController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single().Roles);
}
