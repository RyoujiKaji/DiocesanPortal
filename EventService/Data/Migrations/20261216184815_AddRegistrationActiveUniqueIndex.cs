using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventService.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRegistrationActiveUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"ux_registrations_event_id_user_id_active\" " +
                "ON \"registrations\" (\"event_id\", \"user_id\") " +
                "WHERE \"status\" <> 'cancelled';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "DROP INDEX IF EXISTS \"ux_registrations_event_id_user_id_active\";");
        }
    }
}
