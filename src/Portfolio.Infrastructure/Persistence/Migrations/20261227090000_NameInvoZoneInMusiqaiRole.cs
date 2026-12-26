using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Infrastructure.Persistence.Migrations
{
    /// <summary>MUSIQAI was built at InvoZone, so its role says so. A role edited in the admin since is kept.</summary>
    public partial class NameInvoZoneInMusiqaiRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
            => migrationBuilder.Sql("""
                UPDATE "Projects" SET "MyRole" = 'Senior Game Engineer at InvoZone'
                WHERE "Slug" = 'musiqai' AND trim("MyRole") = 'Senior Game Engineer';
                """);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Content changes aren't undone.
        }
    }
}
