using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MajstorBooking.Api.Migrations
{
    /// <inheritdoc />
    public partial class PricingPerUnitAndSegments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CanSplit",
                table: "Services",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "MinutesPerUnit",
                table: "Services",
                type: "TEXT",
                precision: 8,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PricePerUnit",
                table: "Services",
                type: "TEXT",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QuantityHint",
                table: "Services",
                type: "TEXT",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "Services",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedPrice",
                table: "Requests",
                type: "TEXT",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Quantity",
                table: "Requests",
                type: "TEXT",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "Requests",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WorkSegments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BookingRequestId = table.Column<int>(type: "INTEGER", nullable: false),
                    StartsAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsProposed = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkSegments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkSegments_Requests_BookingRequestId",
                        column: x => x.BookingRequestId,
                        principalTable: "Requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkSegments_BookingRequestId_EndsAt",
                table: "WorkSegments",
                columns: new[] { "BookingRequestId", "EndsAt" });

            // Postojeći zahtevi dobijaju svoj raspored, a duži poslovi smeju da se nastave narednog dana.
            migrationBuilder.Sql("""
                INSERT INTO WorkSegments (BookingRequestId, StartsAt, EndsAt, IsProposed)
                SELECT Id, StartsAt, EndsAt, 0 FROM Requests;
                """);
            migrationBuilder.Sql("""
                INSERT INTO WorkSegments (BookingRequestId, StartsAt, EndsAt, IsProposed)
                SELECT Id, ProposedStartsAt, ProposedEndsAt, 1 FROM Requests WHERE ProposedStartsAt IS NOT NULL;
                """);
            migrationBuilder.Sql("UPDATE Services SET CanSplit = 1 WHERE DurationMinutes >= 240;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkSegments");

            migrationBuilder.DropColumn(
                name: "CanSplit",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "MinutesPerUnit",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "PricePerUnit",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "QuantityHint",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "EstimatedPrice",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "Requests");
        }
    }
}
