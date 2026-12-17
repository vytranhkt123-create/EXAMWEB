using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ExamWeb.Infrastructure.Data.PostgreSqlMigrations
{
    /// <inheritdoc />
    public partial class AddTeacherClassroomOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "WhiteboardSnapshots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "TestStudentAccess",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "Test",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ScheduleAttendances",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "Questions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "OnlineClassStates",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "OnlineClassRooms",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "OnlineChatMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ExamMonitorEvents",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ExamAttempts",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ClassVideoMaterials",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ClassSchedules",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ClassRoomMembers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ClassMaterials",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ChatRooms",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ChatRoomParticipants",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ChatReadReceipts",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ChatReactions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "ChatMessages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "Arenas",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "Answers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeacherId",
                table: "Accounts",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LegacyClassroomAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TeacherId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyClassroomAssignments", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "LegacyClassroomAssignments",
                columns: new[] { "Id", "TeacherId" },
                values: new object[] { 1, null });

            migrationBuilder.CreateIndex(
                name: "IX_WhiteboardSnapshots_TeacherId",
                table: "WhiteboardSnapshots",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_TestStudentAccess_TeacherId",
                table: "TestStudentAccess",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_Test_TeacherId",
                table: "Test",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleAttendances_TeacherId",
                table: "ScheduleAttendances",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_TeacherId",
                table: "Questions",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_OnlineClassStates_TeacherId",
                table: "OnlineClassStates",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_OnlineClassRooms_TeacherId",
                table: "OnlineClassRooms",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_OnlineChatMessages_TeacherId",
                table: "OnlineChatMessages",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamMonitorEvents_TeacherId",
                table: "ExamMonitorEvents",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_TeacherId",
                table: "ExamAttempts",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassVideoMaterials_TeacherId",
                table: "ClassVideoMaterials",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassSchedules_TeacherId",
                table: "ClassSchedules",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassRoomMembers_TeacherId",
                table: "ClassRoomMembers",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassMaterials_TeacherId",
                table: "ClassMaterials",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatRooms_TeacherId",
                table: "ChatRooms",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatRoomParticipants_TeacherId",
                table: "ChatRoomParticipants",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatReadReceipts_TeacherId",
                table: "ChatReadReceipts",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatReactions_TeacherId",
                table: "ChatReactions",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatMessages_TeacherId",
                table: "ChatMessages",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_Arenas_TeacherId",
                table: "Arenas",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_Answers_TeacherId",
                table: "Answers",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_TeacherId",
                table: "Accounts",
                column: "TeacherId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegacyClassroomAssignments");

            migrationBuilder.DropIndex(
                name: "IX_WhiteboardSnapshots_TeacherId",
                table: "WhiteboardSnapshots");

            migrationBuilder.DropIndex(
                name: "IX_TestStudentAccess_TeacherId",
                table: "TestStudentAccess");

            migrationBuilder.DropIndex(
                name: "IX_Test_TeacherId",
                table: "Test");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleAttendances_TeacherId",
                table: "ScheduleAttendances");

            migrationBuilder.DropIndex(
                name: "IX_Questions_TeacherId",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_OnlineClassStates_TeacherId",
                table: "OnlineClassStates");

            migrationBuilder.DropIndex(
                name: "IX_OnlineClassRooms_TeacherId",
                table: "OnlineClassRooms");

            migrationBuilder.DropIndex(
                name: "IX_OnlineChatMessages_TeacherId",
                table: "OnlineChatMessages");

            migrationBuilder.DropIndex(
                name: "IX_ExamMonitorEvents_TeacherId",
                table: "ExamMonitorEvents");

            migrationBuilder.DropIndex(
                name: "IX_ExamAttempts_TeacherId",
                table: "ExamAttempts");

            migrationBuilder.DropIndex(
                name: "IX_ClassVideoMaterials_TeacherId",
                table: "ClassVideoMaterials");

            migrationBuilder.DropIndex(
                name: "IX_ClassSchedules_TeacherId",
                table: "ClassSchedules");

            migrationBuilder.DropIndex(
                name: "IX_ClassRoomMembers_TeacherId",
                table: "ClassRoomMembers");

            migrationBuilder.DropIndex(
                name: "IX_ClassMaterials_TeacherId",
                table: "ClassMaterials");

            migrationBuilder.DropIndex(
                name: "IX_ChatRooms_TeacherId",
                table: "ChatRooms");

            migrationBuilder.DropIndex(
                name: "IX_ChatRoomParticipants_TeacherId",
                table: "ChatRoomParticipants");

            migrationBuilder.DropIndex(
                name: "IX_ChatReadReceipts_TeacherId",
                table: "ChatReadReceipts");

            migrationBuilder.DropIndex(
                name: "IX_ChatReactions_TeacherId",
                table: "ChatReactions");

            migrationBuilder.DropIndex(
                name: "IX_ChatMessages_TeacherId",
                table: "ChatMessages");

            migrationBuilder.DropIndex(
                name: "IX_Arenas_TeacherId",
                table: "Arenas");

            migrationBuilder.DropIndex(
                name: "IX_Answers_TeacherId",
                table: "Answers");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_TeacherId",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "WhiteboardSnapshots");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "TestStudentAccess");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "Test");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ScheduleAttendances");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "OnlineClassStates");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "OnlineClassRooms");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "OnlineChatMessages");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ExamMonitorEvents");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ExamAttempts");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ClassVideoMaterials");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ClassSchedules");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ClassRoomMembers");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ClassMaterials");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ChatRooms");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ChatRoomParticipants");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ChatReadReceipts");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ChatReactions");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "ChatMessages");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "Arenas");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "Answers");

            migrationBuilder.DropColumn(
                name: "TeacherId",
                table: "Accounts");
        }
    }
}
