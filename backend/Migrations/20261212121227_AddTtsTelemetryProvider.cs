using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiAvatar.Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddTtsTelemetryProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TtsTelemetry_MessageId",
                table: "TtsTelemetry");

            migrationBuilder.AddColumn<string>(
                name: "Provider",
                table: "TtsTelemetry",
                type: "TEXT",
                maxLength: 16,
                nullable: false,
                defaultValue: "CosyVoice");

            migrationBuilder.CreateIndex(
                name: "IX_TtsTelemetry_MessageId_Provider",
                table: "TtsTelemetry",
                columns: new[] { "MessageId", "Provider" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM "TtsTelemetry"
                WHERE "Provider" = 'Kokoro'
                  AND "MessageId" IN (SELECT "MessageId" FROM "TtsTelemetry" WHERE "Provider" = 'CosyVoice');
                """);

            migrationBuilder.DropIndex(
                name: "IX_TtsTelemetry_MessageId_Provider",
                table: "TtsTelemetry");

            migrationBuilder.DropColumn(
                name: "Provider",
                table: "TtsTelemetry");

            migrationBuilder.CreateIndex(
                name: "IX_TtsTelemetry_MessageId",
                table: "TtsTelemetry",
                column: "MessageId",
                unique: true);
        }
    }
}
