using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentInformationSys.Migrations
{
    /// <inheritdoc />
    public partial class AddSyllabusUnits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SyllabusUnitId",
                table: "Questions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SyllabusUnitIds",
                table: "PaperPatternSections",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SyllabusUnits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SubjectId = table.Column<int>(type: "int", nullable: false),
                    UnitNumber = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyllabusUnits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SyllabusUnits_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Questions_SyllabusUnitId",
                table: "Questions",
                column: "SyllabusUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_SyllabusUnits_SubjectId_Title",
                table: "SyllabusUnits",
                columns: new[] { "SubjectId", "Title" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SyllabusUnits_SubjectId_UnitNumber",
                table: "SyllabusUnits",
                columns: new[] { "SubjectId", "UnitNumber" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_SyllabusUnits_SyllabusUnitId",
                table: "Questions",
                column: "SyllabusUnitId",
                principalTable: "SyllabusUnits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_SyllabusUnits_SyllabusUnitId",
                table: "Questions");

            migrationBuilder.DropTable(
                name: "SyllabusUnits");

            migrationBuilder.DropIndex(
                name: "IX_Questions_SyllabusUnitId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "SyllabusUnitId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "SyllabusUnitIds",
                table: "PaperPatternSections");
        }
    }
}
