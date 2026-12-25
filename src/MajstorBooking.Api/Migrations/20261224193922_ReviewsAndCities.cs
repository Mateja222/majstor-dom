using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MajstorBooking.Api.Migrations
{
    /// <inheritdoc />
    public partial class ReviewsAndCities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Cities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Search = table.Column<string>(type: "TEXT", maxLength: 110, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Reviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BookingRequestId = table.Column<int>(type: "INTEGER", nullable: false),
                    CraftsmanId = table.Column<int>(type: "INTEGER", nullable: false),
                    Rating = table.Column<int>(type: "INTEGER", nullable: false),
                    Comment = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    Reply = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reviews_Craftsmen_CraftsmanId",
                        column: x => x.CraftsmanId,
                        principalTable: "Craftsmen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reviews_Requests_BookingRequestId",
                        column: x => x.BookingRequestId,
                        principalTable: "Requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CraftsmanCities",
                columns: table => new
                {
                    CitiesId = table.Column<int>(type: "INTEGER", nullable: false),
                    CraftsmanProfileId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CraftsmanCities", x => new { x.CitiesId, x.CraftsmanProfileId });
                    table.ForeignKey(
                        name: "FK_CraftsmanCities_Cities_CitiesId",
                        column: x => x.CitiesId,
                        principalTable: "Cities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CraftsmanCities_Craftsmen_CraftsmanProfileId",
                        column: x => x.CraftsmanProfileId,
                        principalTable: "Craftsmen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Cities",
                columns: new[] { "Id", "Name", "Search" },
                values: new object[,]
                {
                    { 1, "Beograd", "beograd" },
                    { 2, "Novi Sad", "novi sad" },
                    { 3, "Niš", "nis" },
                    { 4, "Kragujevac", "kragujevac" },
                    { 5, "Subotica", "subotica" },
                    { 6, "Zrenjanin", "zrenjanin" },
                    { 7, "Pančevo", "pancevo" },
                    { 8, "Čačak", "cacak" },
                    { 9, "Kraljevo", "kraljevo" },
                    { 10, "Novi Pazar", "novi pazar" },
                    { 11, "Smederevo", "smederevo" },
                    { 12, "Leskovac", "leskovac" },
                    { 13, "Užice", "uzice" },
                    { 14, "Vranje", "vranje" },
                    { 15, "Valjevo", "valjevo" },
                    { 16, "Kruševac", "krusevac" },
                    { 17, "Šabac", "sabac" },
                    { 18, "Požarevac", "pozarevac" },
                    { 19, "Sombor", "sombor" },
                    { 20, "Pirot", "pirot" },
                    { 21, "Zaječar", "zajecar" },
                    { 22, "Kikinda", "kikinda" },
                    { 23, "Sremska Mitrovica", "sremska mitrovica" },
                    { 24, "Jagodina", "jagodina" },
                    { 25, "Vršac", "vrsac" },
                    { 26, "Bor", "bor" },
                    { 27, "Prokuplje", "prokuplje" },
                    { 28, "Loznica", "loznica" },
                    { 29, "Obrenovac", "obrenovac" },
                    { 30, "Lazarevac", "lazarevac" },
                    { 31, "Mladenovac", "mladenovac" },
                    { 32, "Sopot", "sopot" },
                    { 33, "Grocka", "grocka" },
                    { 34, "Barajevo", "barajevo" },
                    { 35, "Surčin", "surcin" },
                    { 36, "Ada", "ada" },
                    { 37, "Aleksandrovac", "aleksandrovac" },
                    { 38, "Aleksinac", "aleksinac" },
                    { 39, "Alibunar", "alibunar" },
                    { 40, "Apatin", "apatin" },
                    { 41, "Aranđelovac", "arandjelovac" },
                    { 42, "Arilje", "arilje" },
                    { 43, "Babušnica", "babusnica" },
                    { 44, "Bač", "bac" },
                    { 45, "Bačka Palanka", "backa palanka" },
                    { 46, "Bačka Topola", "backa topola" },
                    { 47, "Bački Petrovac", "backi petrovac" },
                    { 48, "Bajina Bašta", "bajina basta" },
                    { 49, "Batočina", "batocina" },
                    { 50, "Bečej", "becej" },
                    { 51, "Bela Crkva", "bela crkva" },
                    { 52, "Bela Palanka", "bela palanka" },
                    { 53, "Beočin", "beocin" },
                    { 54, "Blace", "blace" },
                    { 55, "Bogatić", "bogatic" },
                    { 56, "Bojnik", "bojnik" },
                    { 57, "Boljevac", "boljevac" },
                    { 58, "Bosilegrad", "bosilegrad" },
                    { 59, "Brus", "brus" },
                    { 60, "Bujanovac", "bujanovac" },
                    { 61, "Crna Trava", "crna trava" },
                    { 62, "Čajetina", "cajetina" },
                    { 63, "Čoka", "coka" },
                    { 64, "Ćićevac", "cicevac" },
                    { 65, "Ćuprija", "cuprija" },
                    { 66, "Despotovac", "despotovac" },
                    { 67, "Dimitrovgrad", "dimitrovgrad" },
                    { 68, "Doljevac", "doljevac" },
                    { 69, "Gadžin Han", "gadzin han" },
                    { 70, "Golubac", "golubac" },
                    { 71, "Gornji Milanovac", "gornji milanovac" },
                    { 72, "Inđija", "indjija" },
                    { 73, "Irig", "irig" },
                    { 74, "Ivanjica", "ivanjica" },
                    { 75, "Kanjiža", "kanjiza" },
                    { 76, "Kladovo", "kladovo" },
                    { 77, "Knić", "knic" },
                    { 78, "Knjaževac", "knjazevac" },
                    { 79, "Koceljeva", "koceljeva" },
                    { 80, "Kosjerić", "kosjeric" },
                    { 81, "Kovačica", "kovacica" },
                    { 82, "Kovin", "kovin" },
                    { 83, "Krupanj", "krupanj" },
                    { 84, "Kučevo", "kucevo" },
                    { 85, "Kula", "kula" },
                    { 86, "Kuršumlija", "kursumlija" },
                    { 87, "Lajkovac", "lajkovac" },
                    { 88, "Lapovo", "lapovo" },
                    { 89, "Lebane", "lebane" },
                    { 90, "Lučani", "lucani" },
                    { 91, "Ljig", "ljig" },
                    { 92, "Ljubovija", "ljubovija" },
                    { 93, "Majdanpek", "majdanpek" },
                    { 94, "Mali Iđoš", "mali idjos" },
                    { 95, "Mali Zvornik", "mali zvornik" },
                    { 96, "Malo Crniće", "malo crnice" },
                    { 97, "Medveđa", "medvedja" },
                    { 98, "Merošina", "merosina" },
                    { 99, "Mionica", "mionica" },
                    { 100, "Negotin", "negotin" },
                    { 101, "Nova Crnja", "nova crnja" },
                    { 102, "Nova Varoš", "nova varos" },
                    { 103, "Novi Bečej", "novi becej" },
                    { 104, "Novi Kneževac", "novi knezevac" },
                    { 105, "Odžaci", "odzaci" },
                    { 106, "Opovo", "opovo" },
                    { 107, "Osečina", "osecina" },
                    { 108, "Paraćin", "paracin" },
                    { 109, "Pećinci", "pecinci" },
                    { 110, "Petrovac na Mlavi", "petrovac na mlavi" },
                    { 111, "Plandište", "plandiste" },
                    { 112, "Požega", "pozega" },
                    { 113, "Preševo", "presevo" },
                    { 114, "Priboj", "priboj" },
                    { 115, "Prijepolje", "prijepolje" },
                    { 116, "Rača", "raca" },
                    { 117, "Raška", "raska" },
                    { 118, "Ražanj", "razanj" },
                    { 119, "Rekovac", "rekovac" },
                    { 120, "Ruma", "ruma" },
                    { 121, "Sečanj", "secanj" },
                    { 122, "Senta", "senta" },
                    { 123, "Sjenica", "sjenica" },
                    { 124, "Smederevska Palanka", "smederevska palanka" },
                    { 125, "Sokobanja", "sokobanja" },
                    { 126, "Srbobran", "srbobran" },
                    { 127, "Sremski Karlovci", "sremski karlovci" },
                    { 128, "Stara Pazova", "stara pazova" },
                    { 129, "Surdulica", "surdulica" },
                    { 130, "Svilajnac", "svilajnac" },
                    { 131, "Svrljig", "svrljig" },
                    { 132, "Šid", "sid" },
                    { 133, "Temerin", "temerin" },
                    { 134, "Titel", "titel" },
                    { 135, "Topola", "topola" },
                    { 136, "Trgovište", "trgoviste" },
                    { 137, "Trstenik", "trstenik" },
                    { 138, "Tutin", "tutin" },
                    { 139, "Ub", "ub" },
                    { 140, "Varvarin", "varvarin" },
                    { 141, "Velika Plana", "velika plana" },
                    { 142, "Veliko Gradište", "veliko gradiste" },
                    { 143, "Vladičin Han", "vladicin han" },
                    { 144, "Vladimirci", "vladimirci" },
                    { 145, "Vlasotince", "vlasotince" },
                    { 146, "Vrbas", "vrbas" },
                    { 147, "Vrnjačka Banja", "vrnjacka banja" },
                    { 148, "Žabalj", "zabalj" },
                    { 149, "Žabari", "zabari" },
                    { 150, "Žagubica", "zagubica" },
                    { 151, "Žitište", "zitiste" },
                    { 152, "Žitorađa", "zitoradja" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cities_Search",
                table: "Cities",
                column: "Search",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CraftsmanCities_CraftsmanProfileId",
                table: "CraftsmanCities",
                column: "CraftsmanProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_BookingRequestId",
                table: "Reviews",
                column: "BookingRequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_CraftsmanId",
                table: "Reviews",
                column: "CraftsmanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CraftsmanCities");

            migrationBuilder.DropTable(
                name: "Reviews");

            migrationBuilder.DropTable(
                name: "Cities");
        }
    }
}
