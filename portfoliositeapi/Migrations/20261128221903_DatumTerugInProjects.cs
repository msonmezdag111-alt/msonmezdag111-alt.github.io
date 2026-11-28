using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace portfoliositeapi.Migrations
{
    /// <inheritdoc />
    public partial class DatumTerugInProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Datum",
                table: "Projects",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Datum",
                table: "Projects");
        }
    }
}
