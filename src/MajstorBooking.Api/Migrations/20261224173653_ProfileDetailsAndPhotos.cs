using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MajstorBooking.Api.Migrations
{
    /// <inheritdoc />
    public partial class ProfileDetailsAndPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AvatarFile",
                table: "Craftsmen",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ServiceArea",
                table: "Craftsmen",
                type: "TEXT",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Warranty",
                table: "Craftsmen",
                type: "TEXT",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WorkPhotos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CraftsmanId = table.Column<int>(type: "INTEGER", nullable: false),
                    File = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Caption = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkPhotos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkPhotos_Craftsmen_CraftsmanId",
                        column: x => x.CraftsmanId,
                        principalTable: "Craftsmen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkPhotos_CraftsmanId",
                table: "WorkPhotos",
                column: "CraftsmanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkPhotos");

            migrationBuilder.DropColumn(
                name: "AvatarFile",
                table: "Craftsmen");

            migrationBuilder.DropColumn(
                name: "ServiceArea",
                table: "Craftsmen");

            migrationBuilder.DropColumn(
                name: "Warranty",
                table: "Craftsmen");
        }
    }
}
