using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AquaWatch.Data.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Zones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Meters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SerialNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CustomerName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    ZoneId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    InstalledOn = table.Column<DateOnly>(type: "date", nullable: false),
                    LastReadingAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Meters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Meters_Zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Alerts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MeterId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DetectedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsAcknowledged = table.Column<bool>(type: "bit", nullable: false),
                    AcknowledgedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alerts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Alerts_Meters_MeterId",
                        column: x => x.MeterId,
                        principalTable: "Meters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Readings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MeterId = table.Column<int>(type: "int", nullable: false),
                    TimestampUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VolumeLitres = table.Column<double>(type: "float", nullable: false),
                    FlowRateLitresPerMinute = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Readings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Readings_Meters_MeterId",
                        column: x => x.MeterId,
                        principalTable: "Meters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Zones",
                columns: new[] { "Id", "Description", "Name" },
                values: new object[,]
                {
                    { 1, "Simulated service zone", "Riverside" },
                    { 2, "Simulated service zone", "Hillcrest" },
                    { 3, "Simulated service zone", "Old Town" },
                    { 4, "Simulated service zone", "Lakeview" }
                });

            migrationBuilder.InsertData(
                table: "Meters",
                columns: new[] { "Id", "Address", "CustomerName", "InstalledOn", "LastReadingAt", "SerialNumber", "Status", "ZoneId" },
                values: new object[,]
                {
                    { 1, "14 Birch Lane", "Household 01", new DateOnly(2019, 3, 12), null, "AQ-1001", "Active", 1 },
                    { 2, "22 Birch Lane", "Household 02", new DateOnly(2019, 3, 12), null, "AQ-1002", "Active", 1 },
                    { 3, "3 Cedar Court", "Household 03", new DateOnly(2020, 6, 1), null, "AQ-1003", "Active", 1 },
                    { 4, "9 Cedar Court", "Household 04", new DateOnly(2020, 6, 1), null, "AQ-1004", "Active", 1 },
                    { 5, "41 Mill Road", "Household 05", new DateOnly(2021, 2, 15), null, "AQ-1005", "Active", 1 },
                    { 6, "7 Mill Road", "Household 06", new DateOnly(2021, 2, 15), null, "AQ-1006", "Active", 1 },
                    { 7, "58 Mill Road", "Household 07", new DateOnly(2022, 9, 30), null, "AQ-1007", "Active", 1 },
                    { 8, "2 Hill Crest Drive", "Household 08", new DateOnly(2018, 11, 5), null, "AQ-1008", "Active", 2 },
                    { 9, "6 Hill Crest Drive", "Household 09", new DateOnly(2018, 11, 5), null, "AQ-1009", "Active", 2 },
                    { 10, "18 Hill Crest Drive", "Household 10", new DateOnly(2019, 7, 19), null, "AQ-1010", "Active", 2 },
                    { 11, "27 Summit Way", "Household 11", new DateOnly(2020, 4, 22), null, "AQ-1011", "Active", 2 },
                    { 12, "31 Summit Way", "Household 12", new DateOnly(2020, 4, 22), null, "AQ-1012", "Active", 2 },
                    { 13, "5 Summit Way", "Household 13", new DateOnly(2023, 1, 10), null, "AQ-1013", "Active", 2 },
                    { 14, "44 Ridge Avenue", "Household 14", new DateOnly(2023, 1, 10), null, "AQ-1014", "Active", 2 },
                    { 15, "10 Market Street", "Household 15", new DateOnly(2017, 8, 14), null, "AQ-1015", "Active", 3 },
                    { 16, "12 Market Street", "Household 16", new DateOnly(2017, 8, 14), null, "AQ-1016", "Active", 3 },
                    { 17, "16 Market Street", "Household 17", new DateOnly(2018, 5, 28), null, "AQ-1017", "Active", 3 },
                    { 18, "1 Church Lane", "Household 18", new DateOnly(2019, 10, 2), null, "AQ-1018", "Active", 3 },
                    { 19, "4 Church Lane", "Household 19", new DateOnly(2021, 6, 17), null, "AQ-1019", "Active", 3 },
                    { 20, "8 Church Lane", "Household 20", new DateOnly(2022, 3, 8), null, "AQ-1020", "Active", 3 },
                    { 21, "3 Lakeshore Drive", "Household 21", new DateOnly(2020, 9, 9), null, "AQ-1021", "Active", 4 },
                    { 22, "11 Lakeshore Drive", "Household 22", new DateOnly(2020, 9, 9), null, "AQ-1022", "Active", 4 },
                    { 23, "19 Lakeshore Drive", "Household 23", new DateOnly(2021, 11, 23), null, "AQ-1023", "Active", 4 },
                    { 24, "26 Willow Bend", "Household 24", new DateOnly(2022, 5, 12), null, "AQ-1024", "Active", 4 },
                    { 25, "33 Willow Bend", "Household 25", new DateOnly(2024, 4, 4), null, "AQ-1025", "Active", 4 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Alerts_MeterId_Type_IsAcknowledged_DetectedAtUtc",
                table: "Alerts",
                columns: new[] { "MeterId", "Type", "IsAcknowledged", "DetectedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Meters_SerialNumber",
                table: "Meters",
                column: "SerialNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Meters_ZoneId",
                table: "Meters",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_Readings_MeterId_TimestampUtc",
                table: "Readings",
                columns: new[] { "MeterId", "TimestampUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Zones_Name",
                table: "Zones",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Alerts");

            migrationBuilder.DropTable(
                name: "Readings");

            migrationBuilder.DropTable(
                name: "Meters");

            migrationBuilder.DropTable(
                name: "Zones");
        }
    }
}
