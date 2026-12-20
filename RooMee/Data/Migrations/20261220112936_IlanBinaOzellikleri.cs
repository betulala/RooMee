using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RooMee.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlanBinaOzellikleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Asansor",
                table: "Ilanlar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Balkon",
                table: "Ilanlar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "BanyoSayisi",
                table: "Ilanlar",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BinaYasi",
                table: "Ilanlar",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BulunduguKat",
                table: "Ilanlar",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Isitma",
                table: "Ilanlar",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KatSayisi",
                table: "Ilanlar",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Metrekare",
                table: "Ilanlar",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Otopark",
                table: "Ilanlar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SiteIcerisinde",
                table: "Ilanlar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TuvaletSayisi",
                table: "Ilanlar",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Asansor",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "Balkon",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "BanyoSayisi",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "BinaYasi",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "BulunduguKat",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "Isitma",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "KatSayisi",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "Metrekare",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "Otopark",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "SiteIcerisinde",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "TuvaletSayisi",
                table: "Ilanlar");
        }
    }
}
