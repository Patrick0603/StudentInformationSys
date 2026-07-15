using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentInformationSys.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSourceFromQuestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Source",
                table: "Questions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "Questions",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }
    }
}
