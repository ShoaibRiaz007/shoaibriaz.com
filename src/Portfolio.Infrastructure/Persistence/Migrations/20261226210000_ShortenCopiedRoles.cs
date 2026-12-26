using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>Many projects shared the same paragraph as their role. Those become the job title and company, like the
    /// other projects. A role written for one project only is kept.</summary>
    public partial class ShortenCopiedRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("""
                UPDATE "Projects" SET "MyRole" = 'Senior Game Engineer at InvoZone'
                WHERE "MyRole" IN (
                    SELECT "MyRole" FROM "Projects"
                    WHERE "MyRole" LIKE 'As Senior Game Engineer at InvoZone, I worked on %'
                    GROUP BY "MyRole" HAVING count(*) > 1);
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
