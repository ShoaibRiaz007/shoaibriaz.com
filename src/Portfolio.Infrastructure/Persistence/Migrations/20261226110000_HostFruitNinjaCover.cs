using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>Points the Fruit Ninja image at this site's own copy instead of another site's server.</summary>
    public partial class HostFruitNinjaCover : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var (table, column) in new[] { ("Projects", "ImageUrl"), ("ProjectMedia", "Url") })
                migrationBuilder.Sql($"""
                    UPDATE "{table}" SET "{column}" = '/images/projects/fruit-ninja-adventure.jpg'
                    WHERE "{column}" LIKE 'https://img.tapimg.net/market/images/3e03785cd4e30f6d4a36bd03f636a406.jpg%';
                    """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
