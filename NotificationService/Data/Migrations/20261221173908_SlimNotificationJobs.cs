using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NotificationService.Data.Migrations
{
    /// <inheritdoc />
    public partial class SlimNotificationJobs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_notification_jobs_dedupe_key",
                table: "notification_jobs");

            migrationBuilder.DropColumn(
                name: "dedupe_key",
                table: "notification_jobs");

            migrationBuilder.DropColumn(
                name: "payload_json",
                table: "notification_jobs");

            migrationBuilder.DropColumn(
                name: "recipient_email",
                table: "notification_jobs");

            migrationBuilder.DropColumn(
                name: "recipient_name",
                table: "notification_jobs");

            migrationBuilder.AlterColumn<string>(
                name: "user_id",
                table: "notification_jobs",
                type: "character varying(36)",
                maxLength: 36,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(36)",
                oldMaxLength: 36,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "user_id",
                table: "notification_jobs",
                type: "character varying(36)",
                maxLength: 36,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(36)",
                oldMaxLength: 36);

            migrationBuilder.AddColumn<string>(
                name: "dedupe_key",
                table: "notification_jobs",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "payload_json",
                table: "notification_jobs",
                type: "jsonb",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "recipient_email",
                table: "notification_jobs",
                type: "character varying(254)",
                maxLength: 254,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "recipient_name",
                table: "notification_jobs",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "ix_notification_jobs_dedupe_key",
                table: "notification_jobs",
                column: "dedupe_key",
                unique: true);
        }
    }
}
