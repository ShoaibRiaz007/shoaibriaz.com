using Portfolio.Domain.Entities;
using Portfolio.Domain.Services;

namespace Portfolio.Infrastructure.Persistence;

/// <summary>
/// Sample content for a new database: a made-up developer, so a fresh copy of the site shows how each section looks.
/// The person, companies, projects and numbers are invented. Never applied to a table that already holds rows.
/// </summary>
public static class SeedContent
{
    /// <summary>Website is left empty on purpose: pages then name the address they are served from as the official
    /// one, instead of somebody else's.</summary>
    public static Bio Bio() => new()
    {
        FullName = "Alex Morgan",
        Headline = "Software Engineer · C# / .NET · Web & Desktop",
        Tagline = "This is sample content. Sign in to the admin and replace it with your own introduction.",
        About = "Alex Morgan is a made-up developer who shows how this page looks with text in it.\nUse this space for how you got here, what you like working on and what you want to do next. Each line becomes a paragraph.",
        Location = "Springfield",
        YearsExperience = "5+",
        Email = "alex.morgan@example.com",
    };

    public static List<Experience> Experiences() =>
    [
        Role(1, "Senior Software Engineer", "Example Software", "Full-time", "Remote", new DateOnly(2024, 3, 1), null,
            "Sample role: replace it with your current job.\nLead the work on the ordering platform, from design to release.\nReview code and help two junior engineers plan their work."),
        Role(2, "Software Engineer", "Example Software", "Full-time", "Springfield · Hybrid", new DateOnly(2022, 1, 1), new DateOnly(2024, 3, 1),
            "Sample role: two jobs in a row at one company are grouped together.\nBuilt ASP.NET Core APIs and the admin screens that use them."),
        Role(3, "Junior Developer", "Sample Studio", "Full-time", "Springfield · On-site", new DateOnly(2020, 6, 1), new DateOnly(2021, 12, 1),
            "Sample role: one achievement per line works well.\nMaintained internal tools and wrote their first automated tests."),
    ];

    private static Experience Role(int order, string role, string company, string type, string location,
        DateOnly start, DateOnly? end, string description) => new()
    {
        Role = role, Company = company, EmploymentType = type, Location = location,
        StartDate = start, EndDate = end, Period = PeriodFormatter.Format(start, end),
        Description = description, SortOrder = order,
    };

    public static List<Education> Educations() =>
    [
        new() { Institution = "Example University", Degree = "Bachelor's degree", FieldOfStudy = "Computer Science", SortOrder = 1 },
    ];

    public static List<Certification> Certifications() =>
    [
        new() { Name = "Sample Certificate", Issuer = "Example Institute", IssuedOn = new DateOnly(2025, 5, 1), SortOrder = 1 },
    ];

    public static List<Skill> Skills() =>
    [
        new() { Name = "C#", Category = "Backend", Level = 90, SortOrder = 1 },
        new() { Name = "ASP.NET Core", Category = "Backend", Level = 88, SortOrder = 2 },
        new() { Name = "PostgreSQL", Category = "Backend", Level = 80, SortOrder = 3 },
        new() { Name = "TypeScript", Category = "Frontend", Level = 75, SortOrder = 4 },
        new() { Name = "WPF", Category = "Desktop", Level = 78, SortOrder = 5 },
        new() { Name = "Docker", Category = "Practices", Level = 70, SortOrder = 6 },
        new() { Name = "Automated testing", Category = "Practices", Level = 82, SortOrder = 7 },
    ];

    public static List<Service> Services() =>
    [
        new() { Title = "Backend & APIs", Icon = "🧩", SortOrder = 1, Description = "Sample text: say what you do for a team in one or two sentences." },
        new() { Title = "Web front ends", Icon = "🖥️", SortOrder = 2, Description = "Sample text: three or four of these are enough." },
        new() { Title = "Testing & delivery", Icon = "🧭", SortOrder = 3, Description = "Sample text: the icon is any emoji you like." },
    ];

    /// <summary>Hidden: a quote on a live page should come from a real person.</summary>
    public static List<Testimonial> Testimonials() =>
    [
        new() { Author = "Sample Client", AuthorTitle = "Replace with a real name and role", SortOrder = 1, IsPublished = false,
            Quote = "Sample text. Paste a few sentences someone wrote about working with you, then show this item from the list." },
    ];

    public static List<Project> Projects() =>
    [
        new()
        {
            Slug = "sample-ordering-platform", Title = "Ordering Platform", Category = "Web / Backend", IsFeatured = true, SortOrder = 1,
            Metric = "40% fewer support calls",
            Summary = "A made-up ordering system for small shops, with a public storefront and a back office.",
            Description = "Sample project. The description is the longer version of the summary: what it is, who uses it and why it exists.",
            Challenge = "Sample text: orders arrived by phone and email, and nobody could see which ones were done.",
            Solution = "Sample text: one ASP.NET Core API behind both the storefront and the back office.\nEvery status change is recorded, so staff can answer a question without asking around.",
            Outcome = "Sample text: say what changed, with a number only if you can back it up.",
            Highlights = "One API for the storefront and the back office\nA history of every order\nNightly reports by email",
            TechStack = "C#, ASP.NET Core, PostgreSQL, Docker", Timeline = "2024 – Present", MyRole = "Lead developer",
        },
        new()
        {
            Slug = "sample-desktop-report-tool", Title = "Desktop Report Tool", Category = "Desktop", IsFeatured = true, SortOrder = 2,
            Metric = "Reports in 2 minutes, not 30",
            Summary = "A made-up Windows app that turns spreadsheets into finished reports.",
            Description = "Sample project. Add screenshots in the project editor; the first one becomes the cover.",
            Challenge = "Sample text: the same report was put together by hand every Monday.",
            Solution = "Sample text: a WPF app that reads the spreadsheet, checks it and fills in a template.",
            Outcome = "Sample text: the report is ready before the meeting starts.",
            Highlights = "Checks the data before it builds anything\nTemplates that people can edit themselves",
            TechStack = "C#, .NET, WPF, Excel", Timeline = "2023", MyRole = "Developer",
        },
        new()
        {
            Slug = "sample-puzzle-game", Title = "Puzzle Game", Category = "Unity / Games", IsFeatured = true, SortOrder = 3,
            Summary = "A made-up puzzle game with a level editor for its designers.",
            Description = "Sample project. A project without a cover gets generated art, as this one does.",
            Challenge = "Sample text: each new level needed a programmer.",
            Solution = "Sample text: an editor window where designers build, test and save levels themselves.",
            Outcome = "Sample text: designers now add levels without waiting for a build.",
            Highlights = "A level editor inside Unity\nLevels are checked before they are saved",
            TechStack = "Unity, C#", Timeline = "2022", MyRole = "Gameplay programmer",
        },
        new()
        {
            Slug = "sample-open-source-library", Title = "Open Source Library", Category = "Packages", SortOrder = 4,
            Summary = "A made-up helper library that reads settings files.",
            Description = "Sample project. Fill in the GitHub link and the page shows a button to the code.",
            Challenge = "Sample text: every service had its own copy of the same code.",
            Solution = "Sample text: one small package with tests and a clear README.",
            Outcome = "Sample text: one place to fix a bug.",
            Highlights = "No dependencies\nDocumented with examples",
            TechStack = "C#, .NET, NuGet", Timeline = "2021", MyRole = "Author",
        },
    ];
}
