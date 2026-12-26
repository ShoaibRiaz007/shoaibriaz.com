using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>Corrects the misspelled words on the MUSIQAI project. Only those words are replaced, so later edits to
    /// the text are kept.</summary>
    public partial class FixMusiqaiTypos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("""
                UPDATE "Projects" SET
                    "Challenge" = replace(replace(replace(replace("Challenge",
                        'Tectile', 'Tactile'), 'specifacly', 'specifically'), 'gettar', 'guitar'), 'OUD', 'oud'),
                    "Solution" = replace("Solution", 'Vission', 'Vision'),
                    "Summary" = replace("Summary", 'OUD', 'Oud'),
                    "Description" = replace("Description", 'OUD', 'Oud'),
                    "Highlights" = replace("Highlights", 'OUD', 'Oud')
                WHERE "Slug" = 'musiqai';
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
