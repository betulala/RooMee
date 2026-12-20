using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RooMee.Data.Migrations
{
    /// <inheritdoc />
    public partial class GuvenlikKayitlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GuvenlikKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Tur = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    KullaniciId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Eposta = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Yapan = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    IpAdresi = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Detay = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuvenlikKayitlari", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GuvenlikKayitlari_Tarih",
                table: "GuvenlikKayitlari",
                column: "Tarih");

            migrationBuilder.CreateIndex(
                name: "IX_GuvenlikKayitlari_Tur_Tarih",
                table: "GuvenlikKayitlari",
                columns: new[] { "Tur", "Tarih" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GuvenlikKayitlari");
        }
    }
}
