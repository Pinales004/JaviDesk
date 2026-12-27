using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JaviDesk.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BindSessionParticipants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "HostSessionId",
                table: "RemoteSessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RequesterSessionId",
                table: "RemoteSessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HostSessionId",
                table: "Devices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InstallationHash",
                table: "Devices",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PairingExpiresUtc",
                table: "Devices",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RemoteSessions_RequesterSessionId",
                table: "RemoteSessions",
                column: "RequesterSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_Devices_OwnerUserId_InstallationHash",
                table: "Devices",
                columns: new[] { "OwnerUserId", "InstallationHash" },
                unique: true,
                filter: "[OwnerUserId] IS NOT NULL AND [InstallationHash] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RemoteSessions_RequesterSessionId",
                table: "RemoteSessions");

            migrationBuilder.DropIndex(
                name: "IX_Devices_OwnerUserId_InstallationHash",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "HostSessionId",
                table: "RemoteSessions");

            migrationBuilder.DropColumn(
                name: "RequesterSessionId",
                table: "RemoteSessions");

            migrationBuilder.DropColumn(
                name: "HostSessionId",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "InstallationHash",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "PairingExpiresUtc",
                table: "Devices");
        }
    }
}
