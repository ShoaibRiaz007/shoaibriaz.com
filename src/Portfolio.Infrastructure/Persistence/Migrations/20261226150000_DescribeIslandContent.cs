using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>The 3D island no longer has the owner's details in its code, so the hosting article stops saying so.
    /// Text reworded in the admin is left as it is.</summary>
    public partial class DescribeIslandContent : Migration
    {
        public const string Old = "The 3D island still has a few of my own signs and jokes in its code, under `src/Portfolio.World`.";
        public const string New = "The 3D island shows whatever you enter there too.";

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
