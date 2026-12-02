using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonelImza.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RetHatirlatma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AutoReminderCount",
                table: "imza_signing_processes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsRejection",
                table: "imza_signature_evidences",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RejectReason",
                table: "imza_process_documents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RejectedAt",
                table: "imza_process_documents",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AutoReminders",
                table: "imza_companies",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AutoReminderCount",
                table: "imza_signing_processes");

            migrationBuilder.DropColumn(
                name: "IsRejection",
                table: "imza_signature_evidences");

            migrationBuilder.DropColumn(
                name: "RejectReason",
                table: "imza_process_documents");

            migrationBuilder.DropColumn(
                name: "RejectedAt",
                table: "imza_process_documents");

            migrationBuilder.DropColumn(
                name: "AutoReminders",
                table: "imza_companies");
        }
    }
}
