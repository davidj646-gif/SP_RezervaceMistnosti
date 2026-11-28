using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataEntity.Migrations
{
    /// <inheritdoc />
    public partial class _001_Entity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Mistnosti",
                columns: table => new
                {
                    MistnostiId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NazevMistnosti = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Kapacita = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    Datum = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mistnosti", x => x.MistnostiId);
                });

            migrationBuilder.CreateTable(
                name: "Zamestnanci",
                columns: table => new
                {
                    ZamestnanciId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Jmeno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Prijmeni = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    Datum = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zamestnanci", x => x.ZamestnanciId);
                });

            migrationBuilder.CreateTable(
                name: "Rezervace",
                columns: table => new
                {
                    RezervaceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ZamestnanciId = table.Column<int>(type: "int", nullable: false),
                    MistnostiId = table.Column<int>(type: "int", nullable: false),
                    DatumVytvoreni = table.Column<DateTime>(type: "date", nullable: false),
                    CasOd = table.Column<DateTime>(type: "date", nullable: false),
                    CasDo = table.Column<DateTime>(type: "date", nullable: false),
                    Ucel = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    Datum = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rezervace", x => x.RezervaceId);
                    table.ForeignKey(
                        name: "FK_Rezervace_Mistnosti_MistnostiId",
                        column: x => x.MistnostiId,
                        principalTable: "Mistnosti",
                        principalColumn: "MistnostiId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Rezervace_Zamestnanci_ZamestnanciId",
                        column: x => x.ZamestnanciId,
                        principalTable: "Zamestnanci",
                        principalColumn: "ZamestnanciId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rezervace_MistnostiId",
                table: "Rezervace",
                column: "MistnostiId");

            migrationBuilder.CreateIndex(
                name: "IX_Rezervace_ZamestnanciId",
                table: "Rezervace",
                column: "ZamestnanciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Rezervace");

            migrationBuilder.DropTable(
                name: "Mistnosti");

            migrationBuilder.DropTable(
                name: "Zamestnanci");
        }
    }
}
