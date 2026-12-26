using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>Adds the "Build your own" section, with the link to this repository, to the free hosting article in
    /// databases that already hold it. Skipped when the article already links there.</summary>
    public partial class LinkRepositoryInHostingArticle : Migration
    {
        public const string Section = """
            ## Build your own

            The whole site is open source under the MIT license: [ShoaibRiaz007/shoaibriaz.com on GitHub](https://github.com/ShoaibRiaz007/shoaibriaz.com). You can fork it and run your own copy on the same free plans:

            1. Fork the repository, and create a free PostgreSQL database at Neon.
            2. Create a web service on Render from your fork. The repository has the `Dockerfile` and `render.yaml` it needs.
            3. Set `DATABASE_URL` and `Admin__Password` in Render. The app creates its tables on the first start.
            4. Add the three Cloudinary settings if you want uploads to survive a deploy.
            5. In your fork, set the repository variable `SITE_URL` to your own address and enable the **Keep alive** workflow under Actions.

            A new database starts with my profile, projects and articles, so you can see how everything fits together. Replace them with your own in the admin before you share the link. The [README](https://github.com/ShoaibRiaz007/shoaibriaz.com#readme) covers running it locally and every setting.
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql($"""
                UPDATE "Articles" SET "Body" = "Body" || E'\n\n' || '{Section.ReplaceLineEndings("\n").Replace("'", "''")}'
                WHERE "Slug" = 'aspnet-core-free-hosting-render-neon'
                  AND "Body" NOT LIKE '%github.com/ShoaibRiaz007/shoaibriaz.com%';
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
