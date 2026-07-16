using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentInformationSys.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionPaperTemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuestionPaperTemplates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CollegeId = table.Column<int>(type: "int", nullable: false),
                    CollegeDisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LogoPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    HeaderLeftText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    HeaderRightText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FooterText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LogoPosition = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LogoWidth = table.Column<int>(type: "int", nullable: false),
                    LogoHeight = table.Column<int>(type: "int", nullable: false),
                    TextAlignment = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    HeaderFontSize = table.Column<int>(type: "int", nullable: false),
                    BodyFontSize = table.Column<int>(type: "int", nullable: false),
                    SpacingMultiplier = table.Column<double>(type: "float", nullable: false),
                    DividerStyle = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ShowMetadataLabels = table.Column<bool>(type: "bit", nullable: false),
                    ShowPageNumbers = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionPaperTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestionPaperTemplates_Colleges_CollegeId",
                        column: x => x.CollegeId,
                        principalTable: "Colleges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuestionPaperTemplates_CollegeId",
                table: "QuestionPaperTemplates",
                column: "CollegeId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuestionPaperTemplates");
        }
    }
}
