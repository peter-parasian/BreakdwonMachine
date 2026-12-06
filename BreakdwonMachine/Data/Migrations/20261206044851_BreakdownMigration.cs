using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BreakdwonMachine.Data.Migrations
{
    /// <inheritdoc />
    public partial class BreakdownMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Departments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Machines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Machines", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Lines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Lines_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MachineLines",
                columns: table => new
                {
                    MachineId = table.Column<int>(type: "int", nullable: false),
                    LineId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MachineLines", x => new { x.MachineId, x.LineId });
                    table.ForeignKey(
                        name: "FK_MachineLines_Lines_LineId",
                        column: x => x.LineId,
                        principalTable: "Lines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MachineLines_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PasswordHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    AvatarUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Role = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsVerified = table.Column<bool>(type: "bit", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    LineId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Users_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Users_Lines_LineId",
                        column: x => x.LineId,
                        principalTable: "Lines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DamageReports",
                columns: table => new
                {
                    report_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    machine_id = table.Column<int>(type: "int", nullable: false),
                    department_id = table.Column<int>(type: "int", nullable: false),
                    line_id = table.Column<int>(type: "int", nullable: false),
                    reported_by = table.Column<int>(type: "int", nullable: false),
                    reported_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    status = table.Column<bool>(type: "bit", nullable: true),
                    description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DamageReports", x => x.report_id);
                    table.ForeignKey(
                        name: "FK_DamageReports_Departments_department_id",
                        column: x => x.department_id,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DamageReports_Lines_line_id",
                        column: x => x.line_id,
                        principalTable: "Lines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DamageReports_Machines_machine_id",
                        column: x => x.machine_id,
                        principalTable: "Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DamageReports_Users_reported_by",
                        column: x => x.reported_by,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecipientUserId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ReferenceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ReferenceId = table.Column<int>(type: "int", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_Users_RecipientUserId",
                        column: x => x.RecipientUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReplacedByTokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RepairLogs",
                columns: table => new
                {
                    log_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    report_id = table.Column<int>(type: "int", nullable: false),
                    kyt_approval_time = table.Column<DateTime>(type: "datetime2", nullable: true),
                    repair_completion_time = table.Column<DateTime>(type: "datetime2", nullable: true),
                    approval_status = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepairLogs", x => x.log_id);
                    table.ForeignKey(
                        name: "FK_RepairLogs_DamageReports_report_id",
                        column: x => x.report_id,
                        principalTable: "DamageReports",
                        principalColumn: "report_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RepairSchedules",
                columns: table => new
                {
                    schedule_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    report_id = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    schedule_date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    approval_status = table.Column<bool>(type: "bit", nullable: true),
                    description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepairSchedules", x => x.schedule_id);
                    table.ForeignKey(
                        name: "FK_RepairSchedules_DamageReports_report_id",
                        column: x => x.report_id,
                        principalTable: "DamageReports",
                        principalColumn: "report_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RepairSchedules_Users_created_by",
                        column: x => x.created_by,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KYTReports",
                columns: table => new
                {
                    kyt_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    schedule_id = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    approval_status = table.Column<bool>(type: "bit", nullable: true),
                    dangerous_mode = table.Column<int>(type: "int", nullable: false),
                    prepare_process = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    prepare_prediction = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    prepare_control = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    main_process = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    main_prediction = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    main_control = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    confirm_process = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    confirm_prediction = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    confirm_control = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    analysis = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    action = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    reviewed_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KYTReports", x => x.kyt_id);
                    table.ForeignKey(
                        name: "FK_KYTReports_RepairSchedules_schedule_id",
                        column: x => x.schedule_id,
                        principalTable: "RepairSchedules",
                        principalColumn: "schedule_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KYTReports_Users_created_by",
                        column: x => x.created_by,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KYTReports_Users_reviewed_by",
                        column: x => x.reviewed_by,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KYTReportTechnicians",
                columns: table => new
                {
                    kyt_id = table.Column<int>(type: "int", nullable: false),
                    technician_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KYTReportTechnicians", x => new { x.kyt_id, x.technician_id });
                    table.ForeignKey(
                        name: "FK_KYTReportTechnicians_KYTReports_kyt_id",
                        column: x => x.kyt_id,
                        principalTable: "KYTReports",
                        principalColumn: "kyt_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KYTReportTechnicians_Users_technician_id",
                        column: x => x.technician_id,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DamageReports_department_id_line_id_reported_at",
                table: "DamageReports",
                columns: new[] { "department_id", "line_id", "reported_at" });

            migrationBuilder.CreateIndex(
                name: "IX_DamageReports_department_id_reported_at",
                table: "DamageReports",
                columns: new[] { "department_id", "reported_at" });

            migrationBuilder.CreateIndex(
                name: "IX_DamageReports_line_id",
                table: "DamageReports",
                column: "line_id");

            migrationBuilder.CreateIndex(
                name: "IX_DamageReports_machine_id_Open",
                table: "DamageReports",
                column: "machine_id",
                filter: "[status] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DamageReports_machine_id_reported_at",
                table: "DamageReports",
                columns: new[] { "machine_id", "reported_at" });

            migrationBuilder.CreateIndex(
                name: "IX_DamageReports_reported_at",
                table: "DamageReports",
                column: "reported_at")
                .Annotation("SqlServer:Include", new[] { "status", "line_id" });

            migrationBuilder.CreateIndex(
                name: "IX_DamageReports_reported_by",
                table: "DamageReports",
                column: "reported_by");

            migrationBuilder.CreateIndex(
                name: "IX_DamageReports_status",
                table: "DamageReports",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_Name",
                table: "Departments",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KYTReports_approval_status",
                table: "KYTReports",
                column: "approval_status");

            migrationBuilder.CreateIndex(
                name: "IX_KYTReports_created_at",
                table: "KYTReports",
                column: "created_at")
                .Annotation("SqlServer:Include", new[] { "schedule_id", "approval_status" });

            migrationBuilder.CreateIndex(
                name: "IX_KYTReports_created_by",
                table: "KYTReports",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_KYTReports_reviewed_by",
                table: "KYTReports",
                column: "reviewed_by");

            migrationBuilder.CreateIndex(
                name: "IX_KYTReports_schedule_id",
                table: "KYTReports",
                column: "schedule_id")
                .Annotation("SqlServer:Include", new[] { "approval_status" });

            migrationBuilder.CreateIndex(
                name: "IX_KYTReportTechnicians_technician_id",
                table: "KYTReportTechnicians",
                column: "technician_id");

            migrationBuilder.CreateIndex(
                name: "IX_Lines_DepartmentId_Name",
                table: "Lines",
                columns: new[] { "DepartmentId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MachineLines_LineId",
                table: "MachineLines",
                column: "LineId");

            migrationBuilder.CreateIndex(
                name: "IX_Machines_Name",
                table: "Machines",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Machines_Status",
                table: "Machines",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RecipientUserId_CreatedAt",
                table: "Notifications",
                columns: new[] { "RecipientUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RecipientUserId_CreatedAt_Unread",
                table: "Notifications",
                columns: new[] { "RecipientUserId", "CreatedAt" },
                filter: "[IsRead] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RecipientUserId_IsRead_CreatedAt",
                table: "Notifications",
                columns: new[] { "RecipientUserId", "IsRead", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_RecipientUserId_Type_ReferenceId",
                table: "Notifications",
                columns: new[] { "RecipientUserId", "Type", "ReferenceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_ExpiresAt",
                table: "RefreshTokens",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId_RevokedAt_ExpiresAt",
                table: "RefreshTokens",
                columns: new[] { "UserId", "RevokedAt", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_RepairLogs_approval_status",
                table: "RepairLogs",
                column: "approval_status");

            migrationBuilder.CreateIndex(
                name: "IX_RepairLogs_kyt_approval_time",
                table: "RepairLogs",
                column: "kyt_approval_time")
                .Annotation("SqlServer:Include", new[] { "report_id", "repair_completion_time" });

            migrationBuilder.CreateIndex(
                name: "IX_RepairLogs_repair_completion_time",
                table: "RepairLogs",
                column: "repair_completion_time",
                filter: "[repair_completion_time] IS NOT NULL")
                .Annotation("SqlServer:Include", new[] { "report_id", "kyt_approval_time" });

            migrationBuilder.CreateIndex(
                name: "IX_RepairLogs_report_id_approval_status",
                table: "RepairLogs",
                columns: new[] { "report_id", "approval_status" })
                .Annotation("SqlServer:Include", new[] { "kyt_approval_time", "repair_completion_time" });

            migrationBuilder.CreateIndex(
                name: "IX_RepairLogs_report_id_LatestValid",
                table: "RepairLogs",
                column: "report_id",
                filter: "[approval_status] = 1 AND [kyt_approval_time] IS NOT NULL AND [repair_completion_time] IS NOT NULL")
                .Annotation("SqlServer:Include", new[] { "kyt_approval_time", "repair_completion_time" });

            migrationBuilder.CreateIndex(
                name: "IX_RepairSchedules_approval_status",
                table: "RepairSchedules",
                column: "approval_status");

            migrationBuilder.CreateIndex(
                name: "IX_RepairSchedules_created_at",
                table: "RepairSchedules",
                column: "created_at")
                .Annotation("SqlServer:Include", new[] { "report_id", "approval_status" });

            migrationBuilder.CreateIndex(
                name: "IX_RepairSchedules_created_by",
                table: "RepairSchedules",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_RepairSchedules_report_id",
                table: "RepairSchedules",
                column: "report_id")
                .Annotation("SqlServer:Include", new[] { "approval_status" });

            migrationBuilder.CreateIndex(
                name: "IX_RepairSchedules_schedule_date",
                table: "RepairSchedules",
                column: "schedule_date");

            migrationBuilder.CreateIndex(
                name: "IX_Users_DepartmentId",
                table: "Users",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_LineId",
                table: "Users",
                column: "LineId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Role_DepartmentId_IsVerified",
                table: "Users",
                columns: new[] { "Role", "DepartmentId", "IsVerified" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_UserName",
                table: "Users",
                column: "UserName",
                unique: true,
                filter: "[UserName] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KYTReportTechnicians");

            migrationBuilder.DropTable(
                name: "MachineLines");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropTable(
                name: "RepairLogs");

            migrationBuilder.DropTable(
                name: "KYTReports");

            migrationBuilder.DropTable(
                name: "RepairSchedules");

            migrationBuilder.DropTable(
                name: "DamageReports");

            migrationBuilder.DropTable(
                name: "Machines");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Lines");

            migrationBuilder.DropTable(
                name: "Departments");
        }
    }
}
