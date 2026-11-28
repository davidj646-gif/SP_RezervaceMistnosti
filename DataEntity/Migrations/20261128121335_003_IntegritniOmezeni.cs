using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataEntity.Migrations
{
    /// <inheritdoc />
    public partial class _003_IntegritniOmezeni : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Rezervace_Mistnosti_MistnostiId",
                table: "Rezervace");

            migrationBuilder.DropForeignKey(
                name: "FK_Rezervace_Zamestnanci_ZamestnanciId",
                table: "Rezervace");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CasOd",
                table: "Rezervace",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "date");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CasDo",
                table: "Rezervace",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "date");

            // Sloupce typu date neuchovávaly čas. Kontrola se vztahuje na nové a změněné intervaly.
            migrationBuilder.Sql("""
                ALTER TABLE [Rezervace] WITH NOCHECK ADD CONSTRAINT [CK_Rezervace_Interval] CHECK (
                    [CasDo] > [CasOd] AND (
                        DATEDIFF_BIG(SECOND, [CasOd], [CasDo]) < 28800 OR (
                            DATEDIFF_BIG(SECOND, [CasOd], [CasDo]) = 28800 AND
                            DATEPART(NANOSECOND, [CasDo]) <= DATEPART(NANOSECOND, [CasOd])
                        )
                    )
                );

                IF NOT EXISTS (SELECT 1 FROM [Rezervace])
                    ALTER TABLE [Rezervace] WITH CHECK CHECK CONSTRAINT [CK_Rezervace_Interval];
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rezervace_Ucel",
                table: "Rezervace",
                sql: "DATALENGTH(TRIM(\n    NCHAR(9) + NCHAR(10) + NCHAR(11) + NCHAR(12) + NCHAR(13) + NCHAR(32) +\n    NCHAR(133) + NCHAR(160) + NCHAR(5760) +\n    NCHAR(8192) + NCHAR(8193) + NCHAR(8194) + NCHAR(8195) + NCHAR(8196) +\n    NCHAR(8197) + NCHAR(8198) + NCHAR(8199) + NCHAR(8200) + NCHAR(8201) + NCHAR(8202) +\n    NCHAR(8232) + NCHAR(8233) + NCHAR(8239) + NCHAR(8287) + NCHAR(12288)\n    FROM [Ucel] COLLATE Latin1_General_100_BIN2\n)) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Mistnosti_Kapacita",
                table: "Mistnosti",
                sql: "[Kapacita] > 0");

            migrationBuilder.AddForeignKey(
                name: "FK_Rezervace_Mistnosti_MistnostiId",
                table: "Rezervace",
                column: "MistnostiId",
                principalTable: "Mistnosti",
                principalColumn: "MistnostiId");

            migrationBuilder.AddForeignKey(
                name: "FK_Rezervace_Zamestnanci_ZamestnanciId",
                table: "Rezervace",
                column: "ZamestnanciId",
                principalTable: "Zamestnanci",
                principalColumn: "ZamestnanciId");

            migrationBuilder.Sql("""
                EXEC(N'
                    CREATE TRIGGER [TR_Rezervace_Integrita] ON [Rezervace]
                    AFTER INSERT, UPDATE, DELETE
                    AS
                    BEGIN
                        IF ROWCOUNT_BIG() = 0 RETURN;
                        SET NOCOUNT ON;

                        DECLARE @Nyni datetime2 = SYSDATETIME();

                        IF EXISTS (
                            SELECT 1
                            FROM inserted AS i
                            LEFT JOIN deleted AS d ON d.[RezervaceId] = i.[RezervaceId]
                            WHERE d.[RezervaceId] IS NULL AND i.[CasOd] <= @Nyni
                        )
                            THROW 51000, N''Zahájení nové rezervace musí být v budoucnosti.'', 1;

                        IF EXISTS (
                            SELECT 1
                            FROM deleted AS d
                            LEFT JOIN inserted AS i ON i.[RezervaceId] = d.[RezervaceId]
                            WHERE i.[RezervaceId] IS NULL AND d.[CasDo] <= @Nyni
                        )
                            THROW 51001, N''Uskutečněnou rezervaci nelze smazat.'', 1;

                        IF NOT (UPDATE([CasOd]) OR UPDATE([CasDo]) OR UPDATE([MistnostiId]) OR UPDATE([ZamestnanciId]))
                            RETURN;

                        -- Zámky rozsahů chrání před překryvy při souběžných zápisech.
                        IF EXISTS (
                            SELECT 1
                            FROM inserted AS i
                            JOIN [Rezervace] AS r WITH (UPDLOCK, HOLDLOCK)
                              ON r.[MistnostiId] = i.[MistnostiId]
                             AND r.[RezervaceId] <> i.[RezervaceId]
                             AND r.[CasOd] < i.[CasDo]
                             AND i.[CasOd] < r.[CasDo]
                        )
                            THROW 51002, N''Místnost už má v tomto čase jinou rezervaci.'', 1;

                        IF EXISTS (
                            SELECT 1
                            FROM inserted AS i
                            JOIN [Rezervace] AS r WITH (UPDLOCK, HOLDLOCK)
                              ON r.[ZamestnanciId] = i.[ZamestnanciId]
                             AND r.[MistnostiId] <> i.[MistnostiId]
                             AND r.[CasOd] < i.[CasDo]
                             AND i.[CasOd] < r.[CasDo]
                        )
                            THROW 51003, N''Zaměstnanec už má v tomto čase rezervaci jiné místnosti.'', 1;
                    END;
                ');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER [TR_Rezervace_Integrita];");

            migrationBuilder.DropForeignKey(
                name: "FK_Rezervace_Mistnosti_MistnostiId",
                table: "Rezervace");

            migrationBuilder.DropForeignKey(
                name: "FK_Rezervace_Zamestnanci_ZamestnanciId",
                table: "Rezervace");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rezervace_Interval",
                table: "Rezervace");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rezervace_Ucel",
                table: "Rezervace");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Mistnosti_Kapacita",
                table: "Mistnosti");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CasOd",
                table: "Rezervace",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CasDo",
                table: "Rezervace",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddForeignKey(
                name: "FK_Rezervace_Mistnosti_MistnostiId",
                table: "Rezervace",
                column: "MistnostiId",
                principalTable: "Mistnosti",
                principalColumn: "MistnostiId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Rezervace_Zamestnanci_ZamestnanciId",
                table: "Rezervace",
                column: "ZamestnanciId",
                principalTable: "Zamestnanci",
                principalColumn: "ZamestnanciId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
