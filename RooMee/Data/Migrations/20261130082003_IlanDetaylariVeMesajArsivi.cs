using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RooMee.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlanDetaylariVeMesajArsivi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Kullanici1Arsiv",
                table: "Konusmalar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "Kullanici1SilmeTarihi",
                table: "Konusmalar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Kullanici2Arsiv",
                table: "Konusmalar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "Kullanici2SilmeTarihi",
                table: "Konusmalar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CinsiyetTercihi",
                table: "Ilanlar",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Esyali",
                table: "Ilanlar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "EvTipi",
                table: "Ilanlar",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EvdekiKisiSayisi",
                table: "Ilanlar",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FaturalarDahil",
                table: "Ilanlar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "IlanTuru",
                table: "Ilanlar",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "InternetVar",
                table: "Ilanlar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "MusaitlikTarihi",
                table: "Ilanlar",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Kapak",
                table: "IlanFotolari",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kullanici1Arsiv",
                table: "Konusmalar");

            migrationBuilder.DropColumn(
                name: "Kullanici1SilmeTarihi",
                table: "Konusmalar");

            migrationBuilder.DropColumn(
                name: "Kullanici2Arsiv",
                table: "Konusmalar");

            migrationBuilder.DropColumn(
                name: "Kullanici2SilmeTarihi",
                table: "Konusmalar");

            migrationBuilder.DropColumn(
                name: "CinsiyetTercihi",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "Esyali",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "EvTipi",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "EvdekiKisiSayisi",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "FaturalarDahil",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "IlanTuru",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "InternetVar",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "MusaitlikTarihi",
                table: "Ilanlar");

            migrationBuilder.DropColumn(
                name: "Kapak",
                table: "IlanFotolari");
        }
    }
}
