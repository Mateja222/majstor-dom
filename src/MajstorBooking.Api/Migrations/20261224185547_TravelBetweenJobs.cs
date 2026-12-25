using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MajstorBooking.Api.Migrations
{
    /// <inheritdoc />
    public partial class TravelBetweenJobs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IgnoreTravel",
                table: "Requests",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PlaceId",
                table: "Requests",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BaseAddress",
                table: "Craftsmen",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BaseCity",
                table: "Craftsmen",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BasePlaceId",
                table: "Craftsmen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxDistanceKm",
                table: "Craftsmen",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TravelBufferMinutes",
                table: "Craftsmen",
                type: "INTEGER",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.CreateTable(
                name: "Places",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Query = table.Column<string>(type: "TEXT", maxLength: 320, nullable: false),
                    Latitude = table.Column<double>(type: "REAL", nullable: false),
                    Longitude = table.Column<double>(type: "REAL", nullable: false),
                    Label = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    IsApproximate = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Places", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TravelTimes",
                columns: table => new
                {
                    FromPlaceId = table.Column<int>(type: "INTEGER", nullable: false),
                    ToPlaceId = table.Column<int>(type: "INTEGER", nullable: false),
                    Seconds = table.Column<int>(type: "INTEGER", nullable: false),
                    Meters = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TravelTimes", x => new { x.FromPlaceId, x.ToPlaceId });
                });

            migrationBuilder.CreateIndex(
                name: "IX_Requests_PlaceId",
                table: "Requests",
                column: "PlaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Craftsmen_BasePlaceId",
                table: "Craftsmen",
                column: "BasePlaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Places_Query",
                table: "Places",
                column: "Query",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Craftsmen_Places_BasePlaceId",
                table: "Craftsmen",
                column: "BasePlaceId",
                principalTable: "Places",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Requests_Places_PlaceId",
                table: "Requests",
                column: "PlaceId",
                principalTable: "Places",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Craftsmen_Places_BasePlaceId",
                table: "Craftsmen");

            migrationBuilder.DropForeignKey(
                name: "FK_Requests_Places_PlaceId",
                table: "Requests");

            migrationBuilder.DropTable(
                name: "Places");

            migrationBuilder.DropTable(
                name: "TravelTimes");

            migrationBuilder.DropIndex(
                name: "IX_Requests_PlaceId",
                table: "Requests");

            migrationBuilder.DropIndex(
                name: "IX_Craftsmen_BasePlaceId",
                table: "Craftsmen");

            migrationBuilder.DropColumn(
                name: "IgnoreTravel",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "PlaceId",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "BaseAddress",
                table: "Craftsmen");

            migrationBuilder.DropColumn(
                name: "BaseCity",
                table: "Craftsmen");

            migrationBuilder.DropColumn(
                name: "BasePlaceId",
                table: "Craftsmen");

            migrationBuilder.DropColumn(
                name: "MaxDistanceKm",
                table: "Craftsmen");

            migrationBuilder.DropColumn(
                name: "TravelBufferMinutes",
                table: "Craftsmen");
        }
    }
}
