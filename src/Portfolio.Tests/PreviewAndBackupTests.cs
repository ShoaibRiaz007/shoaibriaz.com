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
