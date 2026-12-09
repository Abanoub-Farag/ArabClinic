using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArabClinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduleWeekPattern : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WeekPattern",
                table: "DoctorSchedules",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WeekPattern",
                table: "DoctorSchedules");
        }
    }
}
