using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentInformationSys.Migrations
{
    /// <inheritdoc />
    public partial class RemoveQuestionTopic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Topic",
                table: "Questions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Topic",
                table: "Questions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }
    }
}
