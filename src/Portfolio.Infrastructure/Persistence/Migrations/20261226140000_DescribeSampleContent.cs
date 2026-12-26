using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>Corrects the "Build your own" section of the hosting article: a new copy no longer starts with the
    /// owner's own content. Text reworded in the admin is left as it is.</summary>
    public partial class DescribeSampleContent : Migration
    {
        public const string Old = "A new database starts with my profile, projects and articles, so you can see how everything fits together. Replace them with your own in the admin before you share the link.";
        public const string New = "A new database starts with sample content for a made-up developer, including a short guide to making the site yours. Replace it in the admin before you share the link. The 3D island still has a few of my own signs and jokes in its code, under `src/Portfolio.World`.";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql($"""
                UPDATE "Articles" SET "Body" = replace("Body", '{Old}', '{New}')
                WHERE "Slug" = 'aspnet-core-free-hosting-render-neon';
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
