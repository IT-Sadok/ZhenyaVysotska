using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookingWeb.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddExternalIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                table: "UserProfiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalSource",
                table: "UserProfiles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                table: "Listings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalSource",
                table: "Listings",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_ExternalSource_ExternalId",
                table: "UserProfiles",
                columns: new[] { "ExternalSource", "ExternalId" },
                unique: true,
                filter: "\"ExternalSource\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserProfiles_ExternalReference_BothOrNone",
                table: "UserProfiles",
                sql: "(\"ExternalSource\" IS NULL) = (\"ExternalId\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Listings_ExternalSource_ExternalId",
                table: "Listings",
                columns: new[] { "ExternalSource", "ExternalId" },
                unique: true,
                filter: "\"ExternalSource\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Listings_ExternalReference_BothOrNone",
                table: "Listings",
                sql: "(\"ExternalSource\" IS NULL) = (\"ExternalId\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserProfiles_ExternalSource_ExternalId",
                table: "UserProfiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UserProfiles_ExternalReference_BothOrNone",
                table: "UserProfiles");

            migrationBuilder.DropIndex(
                name: "IX_Listings_ExternalSource_ExternalId",
                table: "Listings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Listings_ExternalReference_BothOrNone",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "ExternalSource",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "ExternalSource",
                table: "Listings");
        }
    }
}
