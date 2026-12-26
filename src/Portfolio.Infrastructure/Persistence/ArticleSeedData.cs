using Portfolio.Domain.Entities;

namespace Portfolio.Infrastructure.Persistence;

/// <summary>
/// The articles a new database starts with: a short guide to setting up this site, which also shows every kind of
/// formatting. Added once, on the first run, so edits made in the admin are never overwritten.
/// Written in the RichText markup.
/// </summary>
public static class ArticleSeedData
{
    public const string PillarSlug = "getting-started-with-this-site";

    public static Article Pillar => new()
    {
        Slug = PillarSlug,
        Title = "Getting Started With This Site",
        Summary = "Everything you see is sample content for a made-up developer. Here is how to make the site yours, in the order that works best.",
        Category = "Guide",
        TechStack = "ASP.NET Core, PostgreSQL",
        PublishedDate = new DateOnly(2026, 1, 4),
        IsPillar = true,
        TargetKeyword = "portfolio site setup",
        Highlights = "Start with your profile, then your projects\nHide what isn't ready instead of deleting it\nReplace these articles last: they explain the rest",
        Body = """"
            Alex Morgan doesn't exist. The profile, jobs, projects and numbers on this site are examples, here to show you what each section looks like with text in it.

            ## Sign in

            Open `/Account/Login`. The user name is `admin` unless you set another one, and the password is the one you chose in the settings. The site has no default password.

            ## A good order

            1. **Profile.** Your name, headline, photo, email and links. They appear on every page. Set *Website* to your own address once you have a domain.
            2. **Projects.** Replace the samples with three or four you are proud of. [Adding projects](/article/adding-projects-and-images) covers covers and galleries.
            3. **Experience, skills and education.** These also fill the CV page.
            4. **Articles.** [Writing articles](/article/writing-articles) shows the formatting.
            5. **Going live.** [Before you share the link](/article/before-you-share-the-link) is a short checklist.

            ## Hide or delete

            Every item has a switch to hide it. A hidden item stays in the admin and disappears from the site, which is useful for something unfinished. Deleting is final.

            ## The 3D island

            The island at `/world` reads your profile and projects, but some of its signs and jokes are written into the code by the person who made it. Look in `src/Portfolio.World` to change them.
            """",
    };

    public static Article Writing => new()
    {
        Slug = "writing-articles",
        Title = "Writing Articles: Formatting by Example",
        Summary = "Headings, lists, code, quotes and links, each shown the way it looks on a page. Open this article in the admin to see how it was typed.",
        Category = "Guide",
        TechStack = "Markdown",
        PublishedDate = new DateOnly(2026, 1, 3),
        PillarSlug = PillarSlug,
        TargetKeyword = "article formatting example",
        Highlights = "Two hash marks start a section\nA blank line starts a new paragraph\nSave as a hidden draft until it's ready",
        Body = """"
            Articles are written in plain text with a few marks for formatting. The editor lists them under *Formatting*.

            ## Text

            You can write **bold**, *italic* and `code`, and link to [another page](/projects) or [another site](https://example.com).

            > A quote stands on its own line.

            ### Lists

            - Use dashes when the order doesn't matter.
            - Keep each point short.

            1. Use numbers when it does.
            2. The numbering continues by itself.

            ## Code

            A block of code names its language:

            ```csharp
            var greeting = "Hello";
            Console.WriteLine($"{greeting}, world");
            ```

            ## Topics

            One article can be the *main guide* of a topic, and others can be part of it. The guide then lists them, and each links back. This article is part of [the guide](/article/getting-started-with-this-site).
            """",
    };

    public static Article AddingProjects => new()
    {
        Slug = "adding-projects-and-images",
        Title = "Adding Projects, Covers and Galleries",
        Summary = "What makes a project page useful to a reader, and how the images work.",
        Category = "Guide",
        TechStack = "Cloudinary",
        PublishedDate = new DateOnly(2026, 1, 2),
        PillarSlug = PillarSlug,
        TargetKeyword = "project case study example",
        Highlights = "Challenge, solution, outcome: a few lines each\nThe first image becomes the cover\nWithout Cloudinary, uploads can be lost on the next deploy",
        Body = """"
            A visitor reads the title, the summary and the picture. Only some go further, so put the point in those three.

            ## The story

            The project page has three parts: the challenge, what you built and the outcome. A few lines each are enough. Say what *you* did, and give a number only when you can explain where it came from.

            ## Images

            Upload screenshots in the project editor. The first one becomes the cover, and you can choose another. A project without a cover shows generated art, and gets its own image when somebody shares the link.

            ## Where uploads are kept

            Uploads go to Cloudinary once its three settings are filled in. Without them, files are saved on the server's own disk. That is fine on your computer. On a host with a temporary disk, they are gone after the next deploy.
            """",
    };

    public static Article GoingLive => new()
    {
        Slug = "before-you-share-the-link",
        Title = "Before You Share the Link: A Short Checklist",
        Summary = "Seven things to check before you send your site to anyone.",
        Category = "Guide",
        TechStack = "Docker, Render, Neon",
        PublishedDate = new DateOnly(2026, 1, 1),
        PillarSlug = PillarSlug,
        TargetKeyword = "portfolio launch checklist",
        Highlights = "No sample content left\nWebsite set to your own address\nA first backup downloaded",
        Body = """"
            1. The name, photo, email and links are yours.
            2. *Website* in the profile is your own address, so search engines credit the right site.
            3. No sample project, job or skill is left.
            4. The sample articles are hidden or replaced.
            5. The privacy page describes your site. It has a built-in text you can edit.
            6. Uploads go to Cloudinary, not to a temporary disk.
            7. You have downloaded a backup from the admin's front page.

            Then open the site on a phone and read it as a stranger would.
            """",
    };

    public static Article Standalone => new()
    {
        Slug = "an-article-on-its-own",
        Title = "An Article on Its Own",
        Summary = "This one belongs to no guide. Most articles won't.",
        Category = "Example",
        TechStack = "C#",
        PublishedDate = new DateOnly(2025, 12, 31),
        TargetKeyword = "standalone article example",
        Highlights = "Not every article needs a topic",
        Body = """"
            Leave *Part of* empty and an article stands alone, like this one. It appears in the list with the others and links to a few recent ones at the end.

            Write about something you worked out the hard way. Those are the articles people search for.
            """",
    };

    public static Article Draft => new()
    {
        Slug = "a-hidden-draft",
        Title = "A Hidden Draft",
        Summary = "Only visible in the admin until you show it.",
        Category = "Example",
        TechStack = "C#",
        PublishedDate = new DateOnly(2025, 12, 30),
        TargetKeyword = "draft example",
        IsPublished = false,
        Highlights = "Hidden items never appear on the site",
        Body = """"
            This article is hidden. Visitors who guess its address get the "not found" page.
            """",
    };

    public static List<Article> All()
    {
        List<Article> all = [Pillar, Writing, AddingProjects, GoingLive, Standalone, Draft];
        for (var i = 0; i < all.Count; i++) all[i].SortOrder = i + 1;
        return all;
    }
}
