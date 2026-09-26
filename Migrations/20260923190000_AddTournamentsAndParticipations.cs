using ArmWrestlingSereda.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArmWrestlingSereda.Migrations;

[DbContext(typeof(ArmWrestlingSeredaContext))]
[Migration("20260923190000_AddTournamentsAndParticipations")]
public partial class AddTournamentsAndParticipations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Tournaments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                City = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                StartsAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Tournaments", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Participations",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ArmwrestlerId = table.Column<int>(type: "int", nullable: false),
                TournamentId = table.Column<int>(type: "int", nullable: false),
                Place = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Participations", x => x.Id);
                table.ForeignKey(
                    name: "FK_Participations_Armwrestler_ArmwrestlerId",
                    column: x => x.ArmwrestlerId,
                    principalTable: "Armwrestler",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Participations_Tournaments_TournamentId",
                    column: x => x.TournamentId,
                    principalTable: "Tournaments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Participations_ArmwrestlerId_TournamentId",
            table: "Participations",
            columns: new[] { "ArmwrestlerId", "TournamentId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Participations_TournamentId",
            table: "Participations",
            column: "TournamentId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Participations");
        migrationBuilder.DropTable(name: "Tournaments");
    }
}
