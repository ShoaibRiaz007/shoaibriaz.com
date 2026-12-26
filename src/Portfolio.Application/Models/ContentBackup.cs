using Portfolio.Domain.Entities;

namespace Portfolio.Application.Models;

/// <summary>Every row of the content tables. Sign-in accounts and visitor statistics are left out on purpose, and
/// uploaded files are listed by address, not included.</summary>
public sealed record ContentBackup(
    DateTime CreatedAt,
    IReadOnlyList<Bio> Bios,
    IReadOnlyList<Project> Projects,
    IReadOnlyList<ProjectMedia> ProjectMedia,
    IReadOnlyList<Article> Articles,
    IReadOnlyList<Experience> Experiences,
    IReadOnlyList<Education> Educations,
    IReadOnlyList<Certification> Certifications,
    IReadOnlyList<Skill> Skills,
    IReadOnlyList<Service> Services,
    IReadOnlyList<Testimonial> Testimonials,
    IReadOnlyList<SitePage> SitePages);
