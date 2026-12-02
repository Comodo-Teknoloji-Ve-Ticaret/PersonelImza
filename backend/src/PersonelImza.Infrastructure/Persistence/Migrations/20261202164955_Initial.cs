using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PersonelImza.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "imza_audit_logs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    Action = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Entity = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    EntityId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_audit_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "imza_companies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ShortName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TaxNumber = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: true),
                    TaxOffice = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LinkValidDays = table.Column<int>(type: "int", nullable: false),
                    PlanName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    PlanEndsAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_companies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "imza_data_protection_keys",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FriendlyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Xml = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_data_protection_keys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "imza_demo_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    EmployeeCount = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ConsentAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_demo_requests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "imza_integration_settings",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    IsSecret = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_integration_settings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "imza_message_logs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProcessId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Channel = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    To = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Error = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_message_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "imza_document_packages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_document_packages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_document_packages_imza_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "imza_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "imza_document_templates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Method = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RequiresEmployerSignature = table.Column<bool>(type: "bit", nullable: false),
                    LegalNote = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CurrentVersion = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_document_templates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_document_templates_imza_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "imza_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "imza_employees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    NationalIdProtected = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NationalIdHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    NationalIdLast2 = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    Position = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Department = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsArchived = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_employees", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_employees_imza_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "imza_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "imza_users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Title = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    NationalIdProtected = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CanCountersign = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SecurityStamp = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    FailedLoginCount = table.Column<int>(type: "int", nullable: false),
                    LockoutEnd = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MustChangePassword = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorSecretProtected = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_users", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_users_imza_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "imza_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "imza_document_package_items",
                columns: table => new
                {
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_document_package_items", x => new { x.PackageId, x.TemplateId });
                    table.ForeignKey(
                        name: "FK_imza_document_package_items_imza_document_packages_PackageId",
                        column: x => x.PackageId,
                        principalTable: "imza_document_packages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_imza_document_package_items_imza_document_templates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "imza_document_templates",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "imza_document_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 1000000, nullable: false),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_document_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_document_versions_imza_document_templates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "imza_document_templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "imza_signing_processes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PackageName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PhoneSnapshot = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EmailSnapshot = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OpenedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmployeeCompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SessionTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    SessionExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FailedOtpCount = table.Column<int>(type: "int", nullable: false),
                    LockedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReminderCount = table.Column<int>(type: "int", nullable: false),
                    LastReminderAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_signing_processes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_signing_processes_imza_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "imza_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_imza_signing_processes_imza_employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "imza_employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "imza_refresh_tokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReplacedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedIp = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_refresh_tokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_refresh_tokens_imza_users_UserId",
                        column: x => x.UserId,
                        principalTable: "imza_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "imza_otp_challenges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProcessId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProcessDocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Purpose = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CodeHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SentTo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_otp_challenges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_otp_challenges_imza_signing_processes_ProcessId",
                        column: x => x.ProcessId,
                        principalTable: "imza_signing_processes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "imza_process_documents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProcessId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Method = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RequiresEmployerSignature = table.Column<bool>(type: "bit", nullable: false),
                    RenderedContent = table.Column<string>(type: "nvarchar(max)", maxLength: 1000000, nullable: false),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PageCount = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EmployeeSignedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmployerSignedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WetSignatureReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WetSignatureNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_process_documents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_process_documents_imza_document_versions_VersionId",
                        column: x => x.VersionId,
                        principalTable: "imza_document_versions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_imza_process_documents_imza_signing_processes_ProcessId",
                        column: x => x.ProcessId,
                        principalTable: "imza_signing_processes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "imza_process_files",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProcessId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Data = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_process_files", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_process_files_imza_signing_processes_ProcessId",
                        column: x => x.ProcessId,
                        principalTable: "imza_signing_processes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "imza_signature_evidences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProcessId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProcessDocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SignerRole = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SignerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SignerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Method = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Statement = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    ScrolledToEnd = table.Column<bool>(type: "bit", nullable: false),
                    ReadSeconds = table.Column<int>(type: "int", nullable: true),
                    OtpChallengeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Provider = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ProviderTransactionId = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    SignatureValue = table.Column<string>(type: "nvarchar(max)", maxLength: 1000000, nullable: true),
                    CertificateSubject = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    CertificateSerial = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CertificateIssuer = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    CertificateNotAfter = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsSimulated = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_signature_evidences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_signature_evidences_imza_process_documents_ProcessDocumentId",
                        column: x => x.ProcessDocumentId,
                        principalTable: "imza_process_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "imza_signature_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProcessId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProcessDocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SignerRole = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SignerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Method = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    TransactionId = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DataHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Error = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imza_signature_requests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imza_signature_requests_imza_process_documents_ProcessDocumentId",
                        column: x => x.ProcessDocumentId,
                        principalTable: "imza_process_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_imza_audit_logs_CompanyId_Id",
                table: "imza_audit_logs",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_imza_audit_logs_CreatedAt",
                table: "imza_audit_logs",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_imza_demo_requests_CreatedAt",
                table: "imza_demo_requests",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_imza_document_package_items_TemplateId",
                table: "imza_document_package_items",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_document_packages_CompanyId",
                table: "imza_document_packages",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_document_templates_CompanyId_Code",
                table: "imza_document_templates",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_imza_document_versions_TemplateId_Version",
                table: "imza_document_versions",
                columns: new[] { "TemplateId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_imza_employees_CompanyId_IsArchived_CreatedAt",
                table: "imza_employees",
                columns: new[] { "CompanyId", "IsArchived", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_imza_employees_CompanyId_NationalIdHash",
                table: "imza_employees",
                columns: new[] { "CompanyId", "NationalIdHash" });

            migrationBuilder.CreateIndex(
                name: "IX_imza_message_logs_CompanyId_CreatedAt",
                table: "imza_message_logs",
                columns: new[] { "CompanyId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_imza_message_logs_ProcessId",
                table: "imza_message_logs",
                column: "ProcessId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_otp_challenges_ProcessId_CreatedAt",
                table: "imza_otp_challenges",
                columns: new[] { "ProcessId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_imza_process_documents_ProcessId_Order",
                table: "imza_process_documents",
                columns: new[] { "ProcessId", "Order" });

            migrationBuilder.CreateIndex(
                name: "IX_imza_process_documents_VersionId",
                table: "imza_process_documents",
                column: "VersionId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_process_files_ProcessId",
                table: "imza_process_files",
                column: "ProcessId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_refresh_tokens_FamilyId",
                table: "imza_refresh_tokens",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_refresh_tokens_TokenHash",
                table: "imza_refresh_tokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_imza_refresh_tokens_UserId",
                table: "imza_refresh_tokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_signature_evidences_ProcessDocumentId",
                table: "imza_signature_evidences",
                column: "ProcessDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_signature_evidences_ProcessId",
                table: "imza_signature_evidences",
                column: "ProcessId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_signature_requests_ProcessDocumentId_CreatedAt",
                table: "imza_signature_requests",
                columns: new[] { "ProcessDocumentId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_imza_signing_processes_CompanyId_CreatedAt",
                table: "imza_signing_processes",
                columns: new[] { "CompanyId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_imza_signing_processes_CompanyId_Status",
                table: "imza_signing_processes",
                columns: new[] { "CompanyId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_imza_signing_processes_EmployeeId",
                table: "imza_signing_processes",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_signing_processes_TokenHash",
                table: "imza_signing_processes",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_imza_users_CompanyId",
                table: "imza_users",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_imza_users_UserName",
                table: "imza_users",
                column: "UserName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "imza_audit_logs");

            migrationBuilder.DropTable(
                name: "imza_data_protection_keys");

            migrationBuilder.DropTable(
                name: "imza_demo_requests");

            migrationBuilder.DropTable(
                name: "imza_document_package_items");

            migrationBuilder.DropTable(
                name: "imza_integration_settings");

            migrationBuilder.DropTable(
                name: "imza_message_logs");

            migrationBuilder.DropTable(
                name: "imza_otp_challenges");

            migrationBuilder.DropTable(
                name: "imza_process_files");

            migrationBuilder.DropTable(
                name: "imza_refresh_tokens");

            migrationBuilder.DropTable(
                name: "imza_signature_evidences");

            migrationBuilder.DropTable(
                name: "imza_signature_requests");

            migrationBuilder.DropTable(
                name: "imza_document_packages");

            migrationBuilder.DropTable(
                name: "imza_users");

            migrationBuilder.DropTable(
                name: "imza_process_documents");

            migrationBuilder.DropTable(
                name: "imza_document_versions");

            migrationBuilder.DropTable(
                name: "imza_signing_processes");

            migrationBuilder.DropTable(
                name: "imza_document_templates");

            migrationBuilder.DropTable(
                name: "imza_employees");

            migrationBuilder.DropTable(
                name: "imza_companies");
        }
    }
}
