using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonelImza.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FormAlanlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FormFilledAt",
                table: "imza_signing_processes",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FormValuesJson",
                table: "imza_signing_processes",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceContent",
                table: "imza_process_documents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FormFilledAt",
                table: "imza_signing_processes");

            migrationBuilder.DropColumn(
                name: "FormValuesJson",
                table: "imza_signing_processes");

            migrationBuilder.DropColumn(
                name: "SourceContent",
                table: "imza_process_documents");
        }
    }
}
