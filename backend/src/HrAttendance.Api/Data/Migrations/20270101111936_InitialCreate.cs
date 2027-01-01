using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace HrAttendance.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20270101111936_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Companies",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Companies", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Shifts",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                OperationType = table.Column<int>(type: "int", nullable: false),
                EmployeeType = table.Column<int>(type: "int", nullable: false),
                StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                DurationHours = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Shifts", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Zones",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Zones", x => x.Id);
                table.ForeignKey(
                    name: "FK_Zones_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Branches",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ZoneId = table.Column<int>(type: "int", nullable: true),
                Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                OperationType = table.Column<int>(type: "int", nullable: false),
                ClosedDay = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Branches", x => x.Id);
                table.ForeignKey(
                    name: "FK_Branches_Zones_ZoneId",
                    column: x => x.ZoneId,
                    principalTable: "Zones",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Employees",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                BranchId = table.Column<int>(type: "int", nullable: false),
                Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                Type = table.Column<int>(type: "int", nullable: false),
                WeeklyOffDay = table.Column<int>(type: "int", nullable: false),
                JoinDate = table.Column<DateOnly>(type: "date", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Employees", x => x.Id);
                table.ForeignKey(
                    name: "FK_Employees_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "LeaveRequests",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EmployeeId = table.Column<int>(type: "int", nullable: false),
                FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Status = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeaveRequests", x => x.Id);
                table.ForeignKey(
                    name: "FK_LeaveRequests_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RosterEntries",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EmployeeId = table.Column<int>(type: "int", nullable: false),
                BranchId = table.Column<int>(type: "int", nullable: false),
                ShiftId = table.Column<int>(type: "int", nullable: false),
                WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                StartAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                EndAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RosterEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_RosterEntries_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RosterEntries_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RosterEntries_Shifts_ShiftId",
                    column: x => x.ShiftId,
                    principalTable: "Shifts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EmployeeId = table.Column<int>(type: "int", nullable: true),
                Username = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Role = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
                table.ForeignKey(
                    name: "FK_Users_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "AttendanceRecords",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EmployeeId = table.Column<int>(type: "int", nullable: false),
                BranchId = table.Column<int>(type: "int", nullable: false),
                RosterEntryId = table.Column<int>(type: "int", nullable: true),
                WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                CheckInAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                CheckOutAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                Status = table.Column<int>(type: "int", nullable: false),
                LateMinutes = table.Column<int>(type: "int", nullable: false),
                EarlyLeaveMinutes = table.Column<int>(type: "int", nullable: false),
                WorkedMinutes = table.Column<int>(type: "int", nullable: false),
                OvertimeMinutes = table.Column<int>(type: "int", nullable: false),
                Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AttendanceRecords", x => x.Id);
                table.ForeignKey(
                    name: "FK_AttendanceRecords_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AttendanceRecords_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AttendanceRecords_RosterEntries_RosterEntryId",
                    column: x => x.RosterEntryId,
                    principalTable: "RosterEntries",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "Shifts",
            columns: new[] { "Id", "DurationHours", "EmployeeType", "Name", "OperationType", "StartTime" },
            values: new object[,]
            {
                { 1, 8, 1, "Morning", 1, new TimeOnly(6, 0, 0) },
                { 2, 8, 1, "Evening", 1, new TimeOnly(14, 0, 0) },
                { 3, 8, 1, "Night", 1, new TimeOnly(22, 0, 0) },
                { 4, 12, 2, "Day 12h", 1, new TimeOnly(6, 0, 0) },
                { 5, 12, 2, "Night 12h", 1, new TimeOnly(18, 0, 0) },
                { 6, 8, 1, "Opening", 2, new TimeOnly(8, 0, 0) },
                { 7, 8, 1, "Closing", 2, new TimeOnly(15, 0, 0) },
                { 8, 12, 2, "Opening 12h", 2, new TimeOnly(8, 0, 0) },
                { 9, 12, 2, "Closing 12h", 2, new TimeOnly(11, 0, 0) },
                { 10, 8, 1, "General", 3, new TimeOnly(9, 0, 0) }
            });

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceRecords_BranchId_WorkDate",
            table: "AttendanceRecords",
            columns: new[] { "BranchId", "WorkDate" });

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceRecords_EmployeeId_WorkDate",
            table: "AttendanceRecords",
            columns: new[] { "EmployeeId", "WorkDate" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceRecords_RosterEntryId",
            table: "AttendanceRecords",
            column: "RosterEntryId");

        migrationBuilder.CreateIndex(
            name: "IX_Branches_Code",
            table: "Branches",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Branches_ZoneId",
            table: "Branches",
            column: "ZoneId");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_BranchId",
            table: "Employees",
            column: "BranchId");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_Code",
            table: "Employees",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_LeaveRequests_EmployeeId",
            table: "LeaveRequests",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_RosterEntries_BranchId_WorkDate",
            table: "RosterEntries",
            columns: new[] { "BranchId", "WorkDate" });

        migrationBuilder.CreateIndex(
            name: "IX_RosterEntries_EmployeeId_WorkDate",
            table: "RosterEntries",
            columns: new[] { "EmployeeId", "WorkDate" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RosterEntries_ShiftId",
            table: "RosterEntries",
            column: "ShiftId");

        migrationBuilder.CreateIndex(
            name: "IX_Users_EmployeeId",
            table: "Users",
            column: "EmployeeId",
            unique: true,
            filter: "[EmployeeId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Username",
            table: "Users",
            column: "Username",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Zones_Code",
            table: "Zones",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Zones_CompanyId",
            table: "Zones",
            column: "CompanyId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AttendanceRecords");

        migrationBuilder.DropTable(
            name: "LeaveRequests");

        migrationBuilder.DropTable(
            name: "Users");

        migrationBuilder.DropTable(
            name: "RosterEntries");

        migrationBuilder.DropTable(
            name: "Employees");

        migrationBuilder.DropTable(
            name: "Shifts");

        migrationBuilder.DropTable(
            name: "Branches");

        migrationBuilder.DropTable(
            name: "Zones");

        migrationBuilder.DropTable(
            name: "Companies");
    }
}
