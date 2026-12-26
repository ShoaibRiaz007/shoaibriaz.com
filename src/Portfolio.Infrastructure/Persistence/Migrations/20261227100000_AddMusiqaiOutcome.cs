using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>Says what the MUSIQAI work delivered, one point per line. An outcome written in the admin is kept.</summary>
    public partial class AddMusiqaiOutcome : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("""
                UPDATE "Projects" SET "Outcome" =
                    'Brought interactive lessons for four instruments (piano, drums, guitar and oud) together in one Apple Vision Pro app.'
                    || chr(10) ||
                    'The custom parser turns piano, drum, guitar and oud MIDI files into accurate sheet music, with the timing taken from each file.'
                WHERE "Slug" = 'musiqai' AND trim("Outcome") = '';
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
