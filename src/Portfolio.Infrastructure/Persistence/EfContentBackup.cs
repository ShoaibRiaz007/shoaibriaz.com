using Microsoft.EntityFrameworkCore;
using Portfolio.Application.Abstractions;
using Portfolio.Application.Models;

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
}
