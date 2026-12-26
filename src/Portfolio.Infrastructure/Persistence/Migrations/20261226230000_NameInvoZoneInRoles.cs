using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>The WINNDER and AR/VR work was done at InvoZone, so their roles say so. A role edited in the admin since
    /// is kept.</summary>
    public partial class NameInvoZoneInRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("""
                UPDATE "Projects" SET "MyRole" = 'Unity and Backend Developer at InvoZone, working with WINNDER''s founding team'
                WHERE "Slug" = 'winnder-real-money-gaming-platform'
                    AND "MyRole" = 'Unity and Backend Developer, working with the founding team';
                UPDATE "Projects" SET "MyRole" = 'Unity XR Developer at InvoZone'
                WHERE "Slug" = 'ar-vr-metaverse-experiences' AND "MyRole" = 'Unity XR Developer';
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
