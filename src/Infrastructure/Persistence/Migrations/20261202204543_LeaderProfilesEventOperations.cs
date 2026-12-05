using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Carpediem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LeaderProfilesEventOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EventFeedback_LeaderUserId",
                schema: "engagement",
                table: "EventFeedback");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ChiefLeaderAssignments_Status",
                schema: "events",
                table: "ChiefLeaderAssignments");

            migrationBuilder.AddColumn<Guid>(
                name: "SubjectLeaderUserId",
                schema: "engagement",
                table: "IncidentReports",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OperationalRevision",
                schema: "events",
                table: "Events",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PickupDetails",
                schema: "events",
                table: "Events",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShareCommentWithLeader",
                schema: "engagement",
                table: "EventFeedback",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EndedAt",
                schema: "events",
                table: "ChiefLeaderAssignments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LeaderProfiles",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    School = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SchoolNotApplicable = table.Column<bool>(type: "bit", nullable: false),
                    University = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UniversityNotApplicable = table.Column<bool>(type: "bit", nullable: false),
                    Skills = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Languages = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    JoinedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaderProfiles", x => x.UserId);
                    table.CheckConstraint("CK_LeaderProfiles_School", "([SchoolNotApplicable] = 1 AND [School] IS NULL) OR ([SchoolNotApplicable] = 0 AND [School] IS NOT NULL AND LEN([School]) > 0)");
                    table.CheckConstraint("CK_LeaderProfiles_University", "([UniversityNotApplicable] = 1 AND [University] IS NULL) OR ([UniversityNotApplicable] = 0 AND [University] IS NOT NULL AND LEN([University]) > 0)");
                    table.ForeignKey(
                        name: "FK_LeaderProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PersonalEventInvitations",
                schema: "staffing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffingCycleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SentByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonalEventInvitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonalEventInvitations_Events_EventId",
                        column: x => x.EventId,
                        principalSchema: "events",
                        principalTable: "Events",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PersonalEventInvitations_StaffingCycles_StaffingCycleId",
                        column: x => x.StaffingCycleId,
                        principalSchema: "events",
                        principalTable: "StaffingCycles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PersonalEventInvitations_Users_RecipientUserId",
                        column: x => x.RecipientUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PersonalEventInvitations_Users_SentByUserId",
                        column: x => x.SentByUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProfilePhotos",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    MediaType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Width = table.Column<int>(type: "int", nullable: false),
                    Height = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProfilePhotos", x => x.UserId);
                    table.CheckConstraint("CK_ProfilePhotos_Normalized", "[MediaType] = 'image/jpeg' AND [Width] BETWEEN 1 AND 1024 AND [Height] BETWEEN 1 AND 1024 AND DATALENGTH([Content]) BETWEEN 1 AND 5242880");
                    table.ForeignKey(
                        name: "FK_ProfilePhotos_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_IncidentReports_SubjectLeaderUserId_ReviewedAt",
                schema: "engagement",
                table: "IncidentReports",
                columns: new[] { "SubjectLeaderUserId", "ReviewedAt" });

            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1 FROM [engagement].[EventFeedback]
                    WHERE [Kind] = 'Leader' AND [LeaderUserId] IS NOT NULL
                    GROUP BY [EventId], [LeaderUserId] HAVING COUNT(*) > 1
                )
                    THROW 51001, 'Resolve duplicate Chief ratings before applying this migration. Existing ratings were preserved.', 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_EventFeedback_EventId_LeaderUserId",
                schema: "engagement",
                table: "EventFeedback",
                columns: new[] { "EventId", "LeaderUserId" },
                unique: true,
                filter: "[Kind] = 'Leader' AND [LeaderUserId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EventFeedback_LeaderUserId_SubmittedAt",
                schema: "engagement",
                table: "EventFeedback",
                columns: new[] { "LeaderUserId", "SubmittedAt" });

            // The appointment migration already created the PendingPerEvent index with SQL.

            migrationBuilder.AddCheckConstraint(
                name: "CK_ChiefLeaderAssignments_Status",
                schema: "events",
                table: "ChiefLeaderAssignments",
                sql: "[Status] IN ('Pending','Active','Declined','Superseded','Expired')");

            migrationBuilder.CreateIndex(
                name: "IX_PersonalEventInvitations_EventId",
                schema: "staffing",
                table: "PersonalEventInvitations",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonalEventInvitations_RecipientUserId",
                schema: "staffing",
                table: "PersonalEventInvitations",
                column: "RecipientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonalEventInvitations_SentByUserId",
                schema: "staffing",
                table: "PersonalEventInvitations",
                column: "SentByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonalEventInvitations_StaffingCycleId_RecipientUserId",
                schema: "staffing",
                table: "PersonalEventInvitations",
                columns: new[] { "StaffingCycleId", "RecipientUserId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_IncidentReports_Users_SubjectLeaderUserId",
                schema: "engagement",
                table: "IncidentReports",
                column: "SubjectLeaderUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1 FROM [events].[ChiefLeaderAssignments] WHERE [Status] IN ('Superseded', 'Expired')
                )
                    THROW 51002, 'Handoff history requires a forward-compatible rollback plan.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_IncidentReports_Users_SubjectLeaderUserId",
                schema: "engagement",
                table: "IncidentReports");

            migrationBuilder.DropTable(
                name: "LeaderProfiles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "PersonalEventInvitations",
                schema: "staffing");

            migrationBuilder.DropTable(
                name: "ProfilePhotos",
                schema: "identity");

            migrationBuilder.DropIndex(
                name: "IX_IncidentReports_SubjectLeaderUserId_ReviewedAt",
                schema: "engagement",
                table: "IncidentReports");

            migrationBuilder.DropIndex(
                name: "IX_EventFeedback_EventId_LeaderUserId",
                schema: "engagement",
                table: "EventFeedback");

            migrationBuilder.DropIndex(
                name: "IX_EventFeedback_LeaderUserId_SubmittedAt",
                schema: "engagement",
                table: "EventFeedback");

            // Keep the original appointment migration's PendingPerEvent index.

            migrationBuilder.DropCheckConstraint(
                name: "CK_ChiefLeaderAssignments_Status",
                schema: "events",
                table: "ChiefLeaderAssignments");

            migrationBuilder.DropColumn(
                name: "SubjectLeaderUserId",
                schema: "engagement",
                table: "IncidentReports");

            migrationBuilder.DropColumn(
                name: "OperationalRevision",
                schema: "events",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "PickupDetails",
                schema: "events",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "ShareCommentWithLeader",
                schema: "engagement",
                table: "EventFeedback");

            migrationBuilder.DropColumn(
                name: "EndedAt",
                schema: "events",
                table: "ChiefLeaderAssignments");

            migrationBuilder.CreateIndex(
                name: "IX_EventFeedback_LeaderUserId",
                schema: "engagement",
                table: "EventFeedback",
                column: "LeaderUserId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ChiefLeaderAssignments_Status",
                schema: "events",
                table: "ChiefLeaderAssignments",
                sql: "[Status] IN ('Pending','Active','Declined')");
        }
    }
}
