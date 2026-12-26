using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>Hides twelve of the owner's projects that have no picture and only a line or two of text. They stay in
    /// the admin, where each can be shown again.</summary>
    public partial class HideThinProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("""
                UPDATE "Projects" SET "IsPublished" = FALSE
                WHERE "Slug" IN (
                    'atomic-golf', 'unity-xr-hand-gesture', 'tire-burners', 'xdog-metadog',
                    'drb-saudi-nft-club', 'vixi-suite', 'twin-tech', 'web-pilot-card-game',
                    'bigstakes5', 'sqrrrl', 'gino-devolution', 'miss-mafia')
                  AND EXISTS (SELECT 1 FROM "Bios" WHERE "Website" IN ('https://www.shoaibriaz.com', 'https://shoaibriaz.com'));
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
