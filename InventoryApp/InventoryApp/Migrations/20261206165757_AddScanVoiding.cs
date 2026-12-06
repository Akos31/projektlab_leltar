using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryApp.Migrations
{
    /// <inheritdoc />
    public partial class AddScanVoiding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsVoided",
                table: "Scans",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "VoidReason",
                table: "Scans",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VoidedAt",
                table: "Scans",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VoidedByUserId",
                table: "Scans",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Scans_VoidedByUserId",
                table: "Scans",
                column: "VoidedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Scans_Users_VoidedByUserId",
                table: "Scans",
                column: "VoidedByUserId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Scans_Users_VoidedByUserId",
                table: "Scans");

            migrationBuilder.DropIndex(
                name: "IX_Scans_VoidedByUserId",
                table: "Scans");

            migrationBuilder.DropColumn(
                name: "IsVoided",
                table: "Scans");

            migrationBuilder.DropColumn(
                name: "VoidReason",
                table: "Scans");

            migrationBuilder.DropColumn(
                name: "VoidedAt",
                table: "Scans");

            migrationBuilder.DropColumn(
                name: "VoidedByUserId",
                table: "Scans");
        }
    }
}
