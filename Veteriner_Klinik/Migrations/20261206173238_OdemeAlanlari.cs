using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Veteriner_Klinik.Migrations
{
    /// <inheritdoc />
    public partial class OdemeAlanlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "OdemeTarihi",
                table: "Randevular",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OdemeYontemi",
                table: "Randevular",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Odendi",
                table: "Randevular",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OdemeTarihi",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "OdemeYontemi",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "Odendi",
                table: "Randevular");
        }
    }
}
