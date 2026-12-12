using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArabClinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAiExaminationClinicSetting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AiExaminationEnabled",
                table: "ClinicSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AiExaminationEnabled",
                table: "ClinicSettings");
        }
    }
}