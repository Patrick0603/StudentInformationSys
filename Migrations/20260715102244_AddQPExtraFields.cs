using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentInformationSys.Migrations
{
    /// <inheritdoc />
    public partial class AddQPExtraFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClassYear",
                table: "PaperPatterns",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Regulation",
                table: "PaperPatterns",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClassYear",
                table: "GeneratedPapers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Regulation",
                table: "GeneratedPapers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClassYear",
                table: "PaperPatterns");

            migrationBuilder.DropColumn(
                name: "Regulation",
                table: "PaperPatterns");

            migrationBuilder.DropColumn(
                name: "ClassYear",
                table: "GeneratedPapers");

            migrationBuilder.DropColumn(
                name: "Regulation",
                table: "GeneratedPapers");
        }
    }
}
