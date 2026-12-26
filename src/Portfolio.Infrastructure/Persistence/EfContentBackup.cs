using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Abstractions;
using Portfolio.Application.Common;
using Portfolio.Application.Models;
using Portfolio.Domain.Entities;

namespace Portfolio.Infrastructure.Persistence;

public class EfContentBackup : IContentBackup
{
    private readonly AppDbContext _db;

    public EfContentBackup(AppDbContext db) => _db = db;

    public async Task<ContentBackup> ReadAsync(CancellationToken ct = default) => new(
        DateTime.UtcNow,
        await _db.Bios.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
        await _db.Projects.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
        await _db.ProjectMedia.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
        await _db.Articles.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
        await _db.Experiences.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
        await _db.Educations.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
        await _db.Certifications.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
        await _db.Skills.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
        await _db.Services.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
        await _db.Testimonials.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct),
        await _db.SitePages.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct));

    public async Task<string?> RestoreAsync(ContentBackup backup, CancellationToken ct = default)
    {
        if (Problem(backup) is { } problem) return problem;
        CleanUrls(backup);
        // The id says which project it belongs to; an embedded copy of the project would be inserted twice.
        foreach (var m in backup.ProjectMedia) m.Project = null;

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await ReplaceAsync(_db.ProjectMedia, [], ct);      // first: it refers to the projects
            await ReplaceAsync(_db.Bios, backup.Bios, ct);
            await ReplaceAsync(_db.Projects, backup.Projects, ct);
            await ReplaceAsync(_db.ProjectMedia, backup.ProjectMedia, ct);
            await ReplaceAsync(_db.Articles, backup.Articles, ct);
            await ReplaceAsync(_db.Experiences, backup.Experiences, ct);
            await ReplaceAsync(_db.Educations, backup.Educations, ct);
            await ReplaceAsync(_db.Certifications, backup.Certifications, ct);
            await ReplaceAsync(_db.Skills, backup.Skills, ct);
            await ReplaceAsync(_db.Services, backup.Services, ct);
            await ReplaceAsync(_db.Testimonials, backup.Testimonials, ct);
            await ReplaceAsync(_db.SitePages, backup.SitePages, ct);
            await transaction.CommitAsync(ct);
            return null;
        }
        catch (DbUpdateException)
        {
            // Duplicate ids or addresses, text that is too long, or missing values: the database checks them all.
            await transaction.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
            return "The backup holds something the database doesn't accept.";
        }
    }

    private static string? Problem(ContentBackup b)
    {
        // A list is null when the file doesn't have it, as with any other JSON file.
        object?[] lists = [b.Bios, b.Projects, b.ProjectMedia, b.Articles, b.Experiences, b.Educations, b.Certifications,
            b.Skills, b.Services, b.Testimonials, b.SitePages];
        if (lists.Any(l => l is null || ((System.Collections.IEnumerable)l).Cast<object?>().Contains(null)))
            return "This isn't a complete backup file from this site.";
        return b.Bios.Count == 1 ? null : "The backup has no profile in it.";
    }

    /// <summary>The same check the edit forms make, so a changed file can't bring in a script address.</summary>
    private static void CleanUrls(ContentBackup backup)
    {
        foreach (var b in backup.Bios)
        {
            b.LinkedIn = UrlValidator.SanitizeOrEmpty(b.LinkedIn);
            b.GitHub = UrlValidator.SanitizeOrEmpty(b.GitHub);
            b.Website = UrlValidator.SanitizeOrEmpty(b.Website);
            b.ResumeUrl = UrlValidator.SanitizeOrEmpty(b.ResumeUrl);
            b.ProfileImageUrl = UrlValidator.SanitizeOrEmpty(b.ProfileImageUrl);
        }
        foreach (var p in backup.Projects)
        {
            p.ProjectUrl = UrlValidator.SanitizeOrEmpty(p.ProjectUrl);
            p.GitHubUrl = UrlValidator.SanitizeOrEmpty(p.GitHubUrl);
            p.ImageUrl = UrlValidator.SanitizeOrEmpty(p.ImageUrl);
        }
        foreach (var m in backup.ProjectMedia) m.Url = UrlValidator.SanitizeOrEmpty(m.Url);
        foreach (var c in backup.Certifications) c.CredentialUrl = UrlValidator.SanitizeOrEmpty(c.CredentialUrl);
    }

    private async Task ReplaceAsync<T>(DbSet<T> table, IReadOnlyList<T> rows, CancellationToken ct) where T : class
    {
        await table.ExecuteDeleteAsync(ct);
        if (rows.Count == 0) return;
        try { table.AddRange(rows); }
        catch (InvalidOperationException ex) { throw new DbUpdateException("Two rows share an id.", ex); }
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();

        if (!_db.Database.IsNpgsql()) return;
        // Rows keep their ids, which leaves the table's counter behind; the next new row would collide.
        var name = _db.Model.FindEntityType(typeof(T))!.GetTableName();
#pragma warning disable EF1002 // the table name comes from the model, not from the file
        await _db.Database.ExecuteSqlRawAsync(
            $"""SELECT setval(pg_get_serial_sequence('"{name}"', 'Id'), (SELECT MAX("Id") FROM "{name}"))""", ct);
#pragma warning restore EF1002
    }
}
