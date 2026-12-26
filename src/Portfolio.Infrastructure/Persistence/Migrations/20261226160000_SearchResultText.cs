using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>Lets the owner write how the home page appears in search results.</summary>
    public partial class SearchResultText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SearchDescription",
                table: "Bios",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SearchTitle",
                table: "Bios",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            // The owner's own site only; any other copy keeps the automatic text until it is filled in.
            migrationBuilder.Sql("""
                UPDATE "Bios" SET
                    "SearchTitle" = 'Shoaib Riaz – .NET & Unity Team Lead in Lahore, Pakistan',
                    "SearchDescription" = 'Shoaib Riaz leads a software team in Lahore, Pakistan, and builds .NET backends, AI features, Office add-ins and Unity games. See projects, articles and CV.'
                WHERE "Website" IN ('https://www.shoaibriaz.com', 'https://shoaibriaz.com');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SearchDescription",
                table: "Bios");

            migrationBuilder.DropColumn(
                name: "SearchTitle",
                table: "Bios");
        }
    }
}
