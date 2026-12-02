using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonelImza.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PdfBelgeVeIslakImzaFotografi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CreatedById",
                table: "imza_process_files",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProcessDocumentId",
                table: "imza_process_files",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "imza_process_documents",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "PageCount",
                table: "imza_document_versions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<byte[]>(
                name: "PdfData",
                table: "imza_document_versions",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PdfFileName",
                table: "imza_document_versions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "imza_document_templates",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_imza_process_files_ProcessDocumentId_Kind",
                table: "imza_process_files",
                columns: new[] { "ProcessDocumentId", "Kind" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_imza_process_files_ProcessDocumentId_Kind",
                table: "imza_process_files");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "imza_process_files");

            migrationBuilder.DropColumn(
                name: "ProcessDocumentId",
                table: "imza_process_files");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "imza_process_documents");

            migrationBuilder.DropColumn(
                name: "PageCount",
                table: "imza_document_versions");

            migrationBuilder.DropColumn(
                name: "PdfData",
                table: "imza_document_versions");

            migrationBuilder.DropColumn(
                name: "PdfFileName",
                table: "imza_document_versions");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "imza_document_templates");
        }
    }
}
