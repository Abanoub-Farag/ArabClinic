using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
#pragma warning disable CA1861 // EF Core generates index column arrays in migration methods.

namespace ArabClinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSymptomAssessmentHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SymptomAssessmentRecords",
                columns: table => new
                {
                    SymptomAssessmentRecordId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SuggestedSpecialization = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PossibleCondition = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Guidance = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SeekEmergencyCare = table.Column<bool>(type: "bit", nullable: false),
                    UsedArtificialIntelligence = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SymptomAssessmentRecords", x => x.SymptomAssessmentRecordId);
                    table.ForeignKey(
                        name: "FK_SymptomAssessmentRecords_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SymptomAssessmentRecords_PatientId_CreatedAt",
                table: "SymptomAssessmentRecords",
                columns: new[] { "PatientId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SymptomAssessmentRecords");
        }
    }
}
