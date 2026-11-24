using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Project.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddObservationHelpData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LithuanianName",
                table: "Observations",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoLicense",
                table: "Observations",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoSourceUrl",
                table: "Observations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoUrl",
                table: "Observations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SpeciesKey",
                table: "Observations",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LithuanianName",
                table: "Observations");

            migrationBuilder.DropColumn(
                name: "PhotoLicense",
                table: "Observations");

            migrationBuilder.DropColumn(
                name: "PhotoSourceUrl",
                table: "Observations");

            migrationBuilder.DropColumn(
                name: "PhotoUrl",
                table: "Observations");

            migrationBuilder.DropColumn(
                name: "SpeciesKey",
                table: "Observations");
        }
    }
}
