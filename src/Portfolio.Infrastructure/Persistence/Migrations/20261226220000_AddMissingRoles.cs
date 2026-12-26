using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>Gives the five projects that showed no role one. A role already written in the admin is kept.</summary>
    public partial class AddMissingRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("""
                UPDATE "Projects" AS p SET "MyRole" = r.role
                FROM (VALUES
                    ('winnder-real-money-gaming-platform', 'Unity and Backend Developer, working with the founding team'),
                    ('ar-vr-metaverse-experiences', 'Unity XR Developer'),
                    ('ads-package-for-unity', 'Unity Developer, designed and built the package'),
                    ('observable-properties-system-for-unity', 'Creator, open source'),
                    ('unity-editor-subclass-selector', 'Creator, open source')
                ) AS r(slug, role)
                WHERE p."Slug" = r.slug AND trim(p."MyRole") = '';
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
