using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentInformationSys.Migrations
{
    /// <inheritdoc />
    public partial class AddCollegeAndCourseToFacultyMember : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Subjects_CourseId",
                table: "Subjects");

            migrationBuilder.DropIndex(
                name: "IX_Students_UserId",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_FacultyMembers_UserId",
                table: "FacultyMembers");

            migrationBuilder.DropIndex(
                name: "IX_Departments_CollegeId",
                table: "Departments");

            migrationBuilder.DropIndex(
                name: "IX_Courses_DepartmentId",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Branches_CourseId",
                table: "Branches");

            migrationBuilder.AlterColumn<int>(
                name: "CollegeId",
                table: "FacultyMembers",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "CourseId",
                table: "FacultyMembers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_CourseId_Code",
                table: "Subjects",
                columns: new[] { "CourseId", "Code" },
                unique: true,
                filter: "[Code] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Students_EnrollmentNumber",
                table: "Students",
                column: "EnrollmentNumber",
                unique: true,
                filter: "[EnrollmentNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Students_RollNumber",
                table: "Students",
                column: "RollNumber",
                unique: true,
                filter: "[RollNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Students_UserId",
                table: "Students",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacultyMembers_CourseId",
                table: "FacultyMembers",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyMembers_EmployeeCode",
                table: "FacultyMembers",
                column: "EmployeeCode",
                unique: true,
                filter: "[EmployeeCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyMembers_UserId",
                table: "FacultyMembers",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Departments_CollegeId_Code",
                table: "Departments",
                columns: new[] { "CollegeId", "Code" },
                unique: true,
                filter: "[Code] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_DepartmentId_Code",
                table: "Courses",
                columns: new[] { "DepartmentId", "Code" },
                unique: true,
                filter: "[Code] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Colleges_Code",
                table: "Colleges",
                column: "Code",
                unique: true,
                filter: "[Code] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Branches_CourseId_Code",
                table: "Branches",
                columns: new[] { "CourseId", "Code" },
                unique: true,
                filter: "[Code] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_FacultyMembers_Courses_CourseId",
                table: "FacultyMembers",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FacultyMembers_Courses_CourseId",
                table: "FacultyMembers");

            migrationBuilder.DropIndex(
                name: "IX_Subjects_CourseId_Code",
                table: "Subjects");

            migrationBuilder.DropIndex(
                name: "IX_Students_EnrollmentNumber",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Students_RollNumber",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Students_UserId",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_FacultyMembers_CourseId",
                table: "FacultyMembers");

            migrationBuilder.DropIndex(
                name: "IX_FacultyMembers_EmployeeCode",
                table: "FacultyMembers");

            migrationBuilder.DropIndex(
                name: "IX_FacultyMembers_UserId",
                table: "FacultyMembers");

            migrationBuilder.DropIndex(
                name: "IX_Departments_CollegeId_Code",
                table: "Departments");

            migrationBuilder.DropIndex(
                name: "IX_Courses_DepartmentId_Code",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Colleges_Code",
                table: "Colleges");

            migrationBuilder.DropIndex(
                name: "IX_Branches_CourseId_Code",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "CourseId",
                table: "FacultyMembers");

            migrationBuilder.AlterColumn<int>(
                name: "CollegeId",
                table: "FacultyMembers",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_CourseId",
                table: "Subjects",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Students_UserId",
                table: "Students",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyMembers_UserId",
                table: "FacultyMembers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_CollegeId",
                table: "Departments",
                column: "CollegeId");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_DepartmentId",
                table: "Courses",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Branches_CourseId",
                table: "Branches",
                column: "CourseId");
        }
    }
}
