using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoomsDay.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCinemaPriceTiers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cinema_price_tiers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CinemaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Format = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SeatTier = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Label = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    PriceKobo = table.Column<int>(type: "integer", nullable: false),
                    PriceKind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ConditionNote = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    SourceUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    LastVerifiedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cinema_price_tiers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_cinema_price_tiers_cinemas_CinemaId",
                        column: x => x.CinemaId,
                        principalTable: "cinemas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cinema_price_tiers_CinemaId_Format",
                table: "cinema_price_tiers",
                columns: new[] { "CinemaId", "Format" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cinema_price_tiers");
        }
    }
}
