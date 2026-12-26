using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>"Ellie the Ellie" had a misspelled address. Its past visits move along, so its view count carries on;
    /// HomeController forwards the old address.</summary>
    public partial class FixEllieAddress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("""
                UPDATE "PageViews" SET "Path" = '/project/ellie-the-ellie'
                WHERE lower("Path") IN ('/project/allie-the-ellie', '/project/allie-the-ellie/')
                    AND EXISTS (SELECT 1 FROM "Projects" WHERE "Slug" = 'allie-the-ellie')
                    AND NOT EXISTS (SELECT 1 FROM "Projects" WHERE "Slug" = 'ellie-the-ellie');
                UPDATE "Projects" SET "Slug" = 'ellie-the-ellie'
                WHERE "Slug" = 'allie-the-ellie'
                    AND NOT EXISTS (SELECT 1 FROM "Projects" WHERE "Slug" = 'ellie-the-ellie');
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
