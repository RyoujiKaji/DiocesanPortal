using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VolunteerService.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUserProjection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_projections");

            migrationBuilder.DropColumn(
                name: "recipient_email",
                table: "reward_requests");

            migrationBuilder.DropColumn(
                name: "recipient_name",
                table: "reward_requests");

            // Ensure every existing reward request has a volunteer profile before adding the FK
            migrationBuilder.Sql(@"
                INSERT INTO volunteer_profiles (user_id, total_hours, points_balance, updated_at)
                SELECT DISTINCT r.user_id, 0, 0, now()
                FROM reward_requests r
                LEFT JOIN volunteer_profiles vp ON vp.user_id = r.user_id
                WHERE vp.user_id IS NULL;

                DELETE FROM reward_requests
                WHERE user_id IS NULL;
            ");

            migrationBuilder.AddForeignKey(
                name: "fk_reward_requests_volunteer_profiles_user_id",
                table: "reward_requests",
                column: "user_id",
                principalTable: "volunteer_profiles",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_reward_requests_volunteer_profiles_user_id",
                table: "reward_requests");

            migrationBuilder.AddColumn<string>(
                name: "recipient_email",
                table: "reward_requests",
                type: "character varying(254)",
                maxLength: 254,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "recipient_name",
                table: "reward_requests",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "user_projections",
                columns: table => new
                {
                    user_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    full_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_projections", x => x.user_id);
                });
        }
    }
}
