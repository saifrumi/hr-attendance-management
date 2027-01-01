using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HrAttendance.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20270101113551_AddEmployeeWeeklyLeave : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EmployeeWeeklyLeaves",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EmployeeId = table.Column<int>(type: "int", nullable: false),
                WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                LeaveDate = table.Column<DateOnly>(type: "date", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmployeeWeeklyLeaves", x => x.Id);
                table.ForeignKey(
                    name: "FK_EmployeeWeeklyLeaves_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EmployeeWeeklyLeaves_EmployeeId_WeekStart",
            table: "EmployeeWeeklyLeaves",
            columns: new[] { "EmployeeId", "WeekStart" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EmployeeWeeklyLeaves");
    }
}
