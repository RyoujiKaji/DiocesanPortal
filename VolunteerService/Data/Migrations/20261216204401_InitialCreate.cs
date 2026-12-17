using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VolunteerService.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "rewards",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    cost_points = table.Column<int>(type: "integer", nullable: false),
                    image_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    available = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rewards", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "volunteer_profiles",
                columns: table => new
                {
                    user_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    total_hours = table.Column<decimal>(type: "numeric", nullable: false),
                    points_balance = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_volunteer_profiles", x => x.user_id);
                    table.CheckConstraint("ck_volunteer_profiles_points_balance_nonneg", "\"points_balance\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "reward_requests",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    user_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    reward_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    cost_points = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    recipient_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    recipient_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reward_requests", x => x.id);
                    table.ForeignKey(
                        name: "fk_reward_requests_rewards_reward_id",
                        column: x => x.reward_id,
                        principalTable: "rewards",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hour_transactions",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    user_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: false),
                    event_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: true),
                    type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    hours = table.Column<decimal>(type: "numeric", nullable: false),
                    points = table.Column<int>(type: "integer", nullable: false),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    related_reward_request_id = table.Column<string>(type: "character varying(36)", maxLength: 36, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hour_transactions", x => x.id);
                    table.ForeignKey(
                        name: "fk_hour_transactions_reward_requests_related_reward_request_id",
                        column: x => x.related_reward_request_id,
                        principalTable: "reward_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_hour_transactions_volunteer_profiles_user_id",
                        column: x => x.user_id,
                        principalTable: "volunteer_profiles",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "rewards",
                columns: new[] { "id", "available", "cost_points", "description", "image_url", "title" },
                values: new object[,]
                {
                    { "11111111-1111-1111-1111-111111111101", true, 200, "Небольшая печатная икона в деревянной рамке.", null, "Икона ручной работы" },
                    { "11111111-1111-1111-1111-111111111102", true, 80, "Подарочное издание в твёрдом переплёте.", null, "Книга «Жития святых»" },
                    { "11111111-1111-1111-1111-111111111103", false, 500, "Однодневная поездка по святым местам (требует набора группы).", null, "Паломническая поездка" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_hour_transactions_created_at",
                table: "hour_transactions",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_hour_transactions_related_reward_request_id",
                table: "hour_transactions",
                column: "related_reward_request_id");

            migrationBuilder.CreateIndex(
                name: "ix_hour_transactions_user_id",
                table: "hour_transactions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_reward_requests_reward_id",
                table: "reward_requests",
                column: "reward_id");

            migrationBuilder.CreateIndex(
                name: "ix_reward_requests_status",
                table: "reward_requests",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_reward_requests_user_id",
                table: "reward_requests",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "hour_transactions");

            migrationBuilder.DropTable(
                name: "reward_requests");

            migrationBuilder.DropTable(
                name: "volunteer_profiles");

            migrationBuilder.DropTable(
                name: "rewards");
        }
    }
}
