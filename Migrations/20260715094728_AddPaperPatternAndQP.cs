using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentInformationSys.Migrations
{
    /// <inheritdoc />
    public partial class AddPaperPatternAndQP : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PaperPatterns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    SubjectId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    ExamType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TotalMarks = table.Column<int>(type: "int", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    CreatedById = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperPatterns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaperPatterns_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperPatterns_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperPatterns_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperPatterns_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperPatterns_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GeneratedPapers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PatternId = table.Column<int>(type: "int", nullable: true),
                    PaperName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SubjectId = table.Column<int>(type: "int", nullable: false),
                    SemesterId = table.Column<int>(type: "int", nullable: false),
                    AcademicYearId = table.Column<int>(type: "int", nullable: false),
                    TotalMarks = table.Column<int>(type: "int", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    ExamDateString = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GeneratedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GeneratedById = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    PDFPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneratedPapers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GeneratedPapers_AcademicYears_AcademicYearId",
                        column: x => x.AcademicYearId,
                        principalTable: "AcademicYears",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GeneratedPapers_AspNetUsers_GeneratedById",
                        column: x => x.GeneratedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GeneratedPapers_PaperPatterns_PatternId",
                        column: x => x.PatternId,
                        principalTable: "PaperPatterns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_GeneratedPapers_Semesters_SemesterId",
                        column: x => x.SemesterId,
                        principalTable: "Semesters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GeneratedPapers_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaperPatternSections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaperPatternId = table.Column<int>(type: "int", nullable: false),
                    SectionName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    QuestionCount = table.Column<int>(type: "int", nullable: false),
                    MarksPerQuestion = table.Column<int>(type: "int", nullable: false),
                    QuestionType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BTLevelDistribution = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DifficultyDistribution = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperPatternSections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaperPatternSections_PaperPatterns_PaperPatternId",
                        column: x => x.PaperPatternId,
                        principalTable: "PaperPatterns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GeneratedPaperQuestions",
                columns: table => new
                {
                    GeneratedPaperId = table.Column<int>(type: "int", nullable: false),
                    QuestionId = table.Column<int>(type: "int", nullable: false),
                    Section = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneratedPaperQuestions", x => new { x.GeneratedPaperId, x.QuestionId });
                    table.ForeignKey(
                        name: "FK_GeneratedPaperQuestions_GeneratedPapers_GeneratedPaperId",
                        column: x => x.GeneratedPaperId,
                        principalTable: "GeneratedPapers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GeneratedPaperQuestions_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "QuestionId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedPaperQuestions_QuestionId",
                table: "GeneratedPaperQuestions",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedPapers_AcademicYearId",
                table: "GeneratedPapers",
                column: "AcademicYearId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedPapers_GeneratedById",
                table: "GeneratedPapers",
                column: "GeneratedById");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedPapers_PatternId",
                table: "GeneratedPapers",
                column: "PatternId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedPapers_SemesterId",
                table: "GeneratedPapers",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneratedPapers_SubjectId",
                table: "GeneratedPapers",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_PaperPatterns_CourseId",
                table: "PaperPatterns",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_PaperPatterns_CreatedById",
                table: "PaperPatterns",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_PaperPatterns_DepartmentId",
                table: "PaperPatterns",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PaperPatterns_SemesterId",
                table: "PaperPatterns",
                column: "SemesterId");

            migrationBuilder.CreateIndex(
                name: "IX_PaperPatterns_SubjectId",
                table: "PaperPatterns",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_PaperPatternSections_PaperPatternId",
                table: "PaperPatternSections",
                column: "PaperPatternId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GeneratedPaperQuestions");

            migrationBuilder.DropTable(
                name: "PaperPatternSections");

            migrationBuilder.DropTable(
                name: "GeneratedPapers");

            migrationBuilder.DropTable(
                name: "PaperPatterns");
        }
    }
}
