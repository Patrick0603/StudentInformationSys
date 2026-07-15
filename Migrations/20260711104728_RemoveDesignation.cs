using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentInformationSys.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDesignation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FacultyMembers_Designations_DesignationId",
                table: "FacultyMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_RegistrationRequests_Designations_DesignationId",
                table: "RegistrationRequests");

            migrationBuilder.DropTable(
                name: "Designations");

            migrationBuilder.DropIndex(
                name: "IX_RegistrationRequests_DesignationId",
                table: "RegistrationRequests");

            migrationBuilder.DropIndex(
                name: "IX_FacultyMembers_DesignationId",
                table: "FacultyMembers");

            migrationBuilder.DropColumn(
                name: "DesignationId",
                table: "RegistrationRequests");

            migrationBuilder.DropColumn(
                name: "DesignationId",
                table: "FacultyMembers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DesignationId",
                table: "RegistrationRequests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DesignationId",
                table: "FacultyMembers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Designations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Designations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationRequests_DesignationId",
                table: "RegistrationRequests",
                column: "DesignationId");

            migrationBuilder.CreateIndex(
                name: "IX_FacultyMembers_DesignationId",
                table: "FacultyMembers",
                column: "DesignationId");

            migrationBuilder.AddForeignKey(
                name: "FK_FacultyMembers_Designations_DesignationId",
                table: "FacultyMembers",
                column: "DesignationId",
                principalTable: "Designations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RegistrationRequests_Designations_DesignationId",
                table: "RegistrationRequests",
                column: "DesignationId",
                principalTable: "Designations",
                principalColumn: "Id");
        }
    }
}
