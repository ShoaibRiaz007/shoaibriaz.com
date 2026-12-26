using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>The owner's projects called the employer "InvoGames"; the experience page and CV say InvoZone. Hidden
    /// projects are corrected too.</summary>
    public partial class NameInvoZoneInProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("""
                UPDATE "Projects" SET
                    "MyRole" = replace("MyRole", 'InvoGames', 'InvoZone'),
                    "Summary" = replace("Summary", 'InvoGames', 'InvoZone'),
                    "Description" = replace("Description", 'InvoGames', 'InvoZone')
                WHERE "MyRole" LIKE '%InvoGames%' OR "Summary" LIKE '%InvoGames%' OR "Description" LIKE '%InvoGames%';
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
