IF OBJECT_ID(N'[imza___EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [imza___EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK_imza___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_audit_logs] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] uniqueidentifier NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UserId] uniqueidentifier NULL,
        [UserName] nvarchar(254) NULL,
        [Action] nvarchar(64) NOT NULL,
        [Entity] nvarchar(64) NULL,
        [EntityId] nvarchar(64) NULL,
        [Details] nvarchar(2000) NULL,
        [Ip] nvarchar(64) NULL,
        CONSTRAINT [PK_imza_audit_logs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_companies] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [ShortName] nvarchar(40) NOT NULL,
        [TaxNumber] nvarchar(11) NULL,
        [TaxOffice] nvarchar(80) NULL,
        [Address] nvarchar(500) NULL,
        [Phone] nvarchar(20) NULL,
        [Email] nvarchar(254) NULL,
        [IsActive] bit NOT NULL,
        [LinkValidDays] int NOT NULL,
        [PlanName] nvarchar(40) NOT NULL,
        [PlanEndsAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_imza_companies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_data_protection_keys] (
        [Id] int NOT NULL IDENTITY,
        [FriendlyName] nvarchar(200) NULL,
        [Xml] nvarchar(max) NULL,
        CONSTRAINT [PK_imza_data_protection_keys] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_demo_requests] (
        [Id] uniqueidentifier NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [FullName] nvarchar(120) NOT NULL,
        [CompanyName] nvarchar(200) NOT NULL,
        [Phone] nvarchar(20) NOT NULL,
        [Email] nvarchar(254) NULL,
        [EmployeeCount] nvarchar(30) NULL,
        [Message] nvarchar(1000) NULL,
        [Source] nvarchar(200) NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [Ip] nvarchar(64) NULL,
        [ConsentAt] datetime2 NOT NULL,
        CONSTRAINT [PK_imza_demo_requests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_integration_settings] (
        [Key] nvarchar(64) NOT NULL,
        [Value] nvarchar(4000) NULL,
        [IsSecret] bit NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [UpdatedById] uniqueidentifier NULL,
        CONSTRAINT [PK_imza_integration_settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_message_logs] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NULL,
        [ProcessId] uniqueidentifier NULL,
        [Channel] nvarchar(10) NOT NULL,
        [To] nvarchar(254) NOT NULL,
        [Subject] nvarchar(250) NULL,
        [Body] nvarchar(4000) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Provider] nvarchar(40) NOT NULL,
        [ProviderMessageId] nvarchar(120) NULL,
        [Error] nvarchar(400) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_imza_message_logs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_document_packages] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Description] nvarchar(400) NULL,
        [IsDefault] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_imza_document_packages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_document_packages_imza_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [imza_companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_document_templates] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Category] nvarchar(60) NULL,
        [Method] nvarchar(20) NOT NULL,
        [RequiresEmployerSignature] bit NOT NULL,
        [LegalNote] nvarchar(400) NULL,
        [IsActive] bit NOT NULL,
        [CurrentVersion] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_imza_document_templates] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_document_templates_imza_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [imza_companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_employees] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [FirstName] nvarchar(60) NOT NULL,
        [LastName] nvarchar(60) NOT NULL,
        [NationalIdProtected] nvarchar(1000) NULL,
        [NationalIdHash] nvarchar(64) NULL,
        [NationalIdLast2] nvarchar(2) NULL,
        [Phone] nvarchar(20) NOT NULL,
        [Email] nvarchar(254) NULL,
        [Position] nvarchar(100) NULL,
        [Department] nvarchar(100) NULL,
        [StartDate] date NULL,
        [IsArchived] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_imza_employees] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_employees_imza_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [imza_companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_users] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NULL,
        [UserName] nvarchar(254) NOT NULL,
        [FullName] nvarchar(120) NOT NULL,
        [Phone] nvarchar(20) NULL,
        [Title] nvarchar(80) NULL,
        [NationalIdProtected] nvarchar(1000) NULL,
        [Role] nvarchar(20) NOT NULL,
        [CanCountersign] bit NOT NULL,
        [PasswordHash] nvarchar(200) NOT NULL,
        [SecurityStamp] nvarchar(64) NOT NULL,
        [IsActive] bit NOT NULL,
        [FailedLoginCount] int NOT NULL,
        [LockoutEnd] datetime2 NULL,
        [LastLoginAt] datetime2 NULL,
        [MustChangePassword] bit NOT NULL,
        [TwoFactorSecretProtected] nvarchar(1000) NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_imza_users] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_users_imza_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [imza_companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_document_package_items] (
        [PackageId] uniqueidentifier NOT NULL,
        [TemplateId] uniqueidentifier NOT NULL,
        [Order] int NOT NULL,
        CONSTRAINT [PK_imza_document_package_items] PRIMARY KEY ([PackageId], [TemplateId]),
        CONSTRAINT [FK_imza_document_package_items_imza_document_packages_PackageId] FOREIGN KEY ([PackageId]) REFERENCES [imza_document_packages] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_imza_document_package_items_imza_document_templates_TemplateId] FOREIGN KEY ([TemplateId]) REFERENCES [imza_document_templates] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_document_versions] (
        [Id] uniqueidentifier NOT NULL,
        [TemplateId] uniqueidentifier NOT NULL,
        [Version] int NOT NULL,
        [Content] nvarchar(max) NOT NULL,
        [ContentHash] nvarchar(64) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedById] uniqueidentifier NULL,
        CONSTRAINT [PK_imza_document_versions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_document_versions_imza_document_templates_TemplateId] FOREIGN KEY ([TemplateId]) REFERENCES [imza_document_templates] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_signing_processes] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [PackageId] uniqueidentifier NULL,
        [PackageName] nvarchar(120) NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [PhoneSnapshot] nvarchar(20) NOT NULL,
        [EmailSnapshot] nvarchar(254) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CreatedById] uniqueidentifier NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [OpenedAt] datetime2 NULL,
        [VerifiedAt] datetime2 NULL,
        [EmployeeCompletedAt] datetime2 NULL,
        [CompletedAt] datetime2 NULL,
        [CancelledAt] datetime2 NULL,
        [CancelReason] nvarchar(300) NULL,
        [SessionTokenHash] nvarchar(64) NULL,
        [SessionExpiresAt] datetime2 NULL,
        [FailedOtpCount] int NOT NULL,
        [LockedAt] datetime2 NULL,
        [ReminderCount] int NOT NULL,
        [LastReminderAt] datetime2 NULL,
        CONSTRAINT [PK_imza_signing_processes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_signing_processes_imza_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [imza_companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_imza_signing_processes_imza_employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [imza_employees] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_refresh_tokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [FamilyId] uniqueidentifier NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [RevokedAt] datetime2 NULL,
        [ReplacedById] uniqueidentifier NULL,
        [CreatedIp] nvarchar(64) NULL,
        [UserAgent] nvarchar(300) NULL,
        CONSTRAINT [PK_imza_refresh_tokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_refresh_tokens_imza_users_UserId] FOREIGN KEY ([UserId]) REFERENCES [imza_users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_otp_challenges] (
        [Id] uniqueidentifier NOT NULL,
        [ProcessId] uniqueidentifier NOT NULL,
        [ProcessDocumentId] uniqueidentifier NULL,
        [Purpose] nvarchar(20) NOT NULL,
        [CodeHash] nvarchar(64) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [Attempts] int NOT NULL,
        [ConsumedAt] datetime2 NULL,
        [SentTo] nvarchar(40) NOT NULL,
        [Ip] nvarchar(64) NULL,
        CONSTRAINT [PK_imza_otp_challenges] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_otp_challenges_imza_signing_processes_ProcessId] FOREIGN KEY ([ProcessId]) REFERENCES [imza_signing_processes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_process_documents] (
        [Id] uniqueidentifier NOT NULL,
        [ProcessId] uniqueidentifier NOT NULL,
        [TemplateId] uniqueidentifier NOT NULL,
        [VersionId] uniqueidentifier NOT NULL,
        [VersionNo] int NOT NULL,
        [Order] int NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Method] nvarchar(20) NOT NULL,
        [RequiresEmployerSignature] bit NOT NULL,
        [RenderedContent] nvarchar(max) NOT NULL,
        [ContentHash] nvarchar(64) NOT NULL,
        [PageCount] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [EmployeeSignedAt] datetime2 NULL,
        [EmployerSignedAt] datetime2 NULL,
        [WetSignatureReceivedAt] datetime2 NULL,
        [WetSignatureNote] nvarchar(300) NULL,
        CONSTRAINT [PK_imza_process_documents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_process_documents_imza_document_versions_VersionId] FOREIGN KEY ([VersionId]) REFERENCES [imza_document_versions] ([Id]),
        CONSTRAINT [FK_imza_process_documents_imza_signing_processes_ProcessId] FOREIGN KEY ([ProcessId]) REFERENCES [imza_signing_processes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_process_files] (
        [Id] uniqueidentifier NOT NULL,
        [ProcessId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [FileName] nvarchar(200) NOT NULL,
        [ContentType] nvarchar(60) NOT NULL,
        [Data] varbinary(max) NOT NULL,
        [Sha256] nvarchar(64) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_imza_process_files] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_process_files_imza_signing_processes_ProcessId] FOREIGN KEY ([ProcessId]) REFERENCES [imza_signing_processes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_signature_evidences] (
        [Id] uniqueidentifier NOT NULL,
        [ProcessId] uniqueidentifier NOT NULL,
        [ProcessDocumentId] uniqueidentifier NOT NULL,
        [SignerRole] nvarchar(20) NOT NULL,
        [SignerName] nvarchar(200) NOT NULL,
        [SignerUserId] uniqueidentifier NULL,
        [Method] nvarchar(20) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [Ip] nvarchar(64) NULL,
        [UserAgent] nvarchar(300) NULL,
        [ContentHash] nvarchar(64) NOT NULL,
        [Statement] nvarchar(400) NOT NULL,
        [ScrolledToEnd] bit NOT NULL,
        [ReadSeconds] int NULL,
        [OtpChallengeId] uniqueidentifier NULL,
        [Provider] nvarchar(60) NULL,
        [ProviderTransactionId] nvarchar(120) NULL,
        [SignatureValue] nvarchar(max) NULL,
        [CertificateSubject] nvarchar(400) NULL,
        [CertificateSerial] nvarchar(100) NULL,
        [CertificateIssuer] nvarchar(400) NULL,
        [CertificateNotAfter] datetime2 NULL,
        [IsSimulated] bit NOT NULL,
        CONSTRAINT [PK_imza_signature_evidences] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_signature_evidences_imza_process_documents_ProcessDocumentId] FOREIGN KEY ([ProcessDocumentId]) REFERENCES [imza_process_documents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE TABLE [imza_signature_requests] (
        [Id] uniqueidentifier NOT NULL,
        [ProcessId] uniqueidentifier NOT NULL,
        [ProcessDocumentId] uniqueidentifier NOT NULL,
        [SignerRole] nvarchar(20) NOT NULL,
        [SignerUserId] uniqueidentifier NULL,
        [Method] nvarchar(20) NOT NULL,
        [Provider] nvarchar(60) NOT NULL,
        [TransactionId] nvarchar(120) NULL,
        [Status] nvarchar(20) NOT NULL,
        [Phone] nvarchar(20) NULL,
        [DataHash] nvarchar(64) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        [Error] nvarchar(400) NULL,
        [Ip] nvarchar(64) NULL,
        [UserAgent] nvarchar(300) NULL,
        CONSTRAINT [PK_imza_signature_requests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_imza_signature_requests_imza_process_documents_ProcessDocumentId] FOREIGN KEY ([ProcessDocumentId]) REFERENCES [imza_process_documents] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_audit_logs_CompanyId_Id] ON [imza_audit_logs] ([CompanyId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_audit_logs_CreatedAt] ON [imza_audit_logs] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_demo_requests_CreatedAt] ON [imza_demo_requests] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_document_package_items_TemplateId] ON [imza_document_package_items] ([TemplateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_document_packages_CompanyId] ON [imza_document_packages] ([CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_imza_document_templates_CompanyId_Code] ON [imza_document_templates] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_imza_document_versions_TemplateId_Version] ON [imza_document_versions] ([TemplateId], [Version]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_employees_CompanyId_IsArchived_CreatedAt] ON [imza_employees] ([CompanyId], [IsArchived], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_employees_CompanyId_NationalIdHash] ON [imza_employees] ([CompanyId], [NationalIdHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_message_logs_CompanyId_CreatedAt] ON [imza_message_logs] ([CompanyId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_message_logs_ProcessId] ON [imza_message_logs] ([ProcessId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_otp_challenges_ProcessId_CreatedAt] ON [imza_otp_challenges] ([ProcessId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_process_documents_ProcessId_Order] ON [imza_process_documents] ([ProcessId], [Order]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_process_documents_VersionId] ON [imza_process_documents] ([VersionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_process_files_ProcessId] ON [imza_process_files] ([ProcessId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_refresh_tokens_FamilyId] ON [imza_refresh_tokens] ([FamilyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_imza_refresh_tokens_TokenHash] ON [imza_refresh_tokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_refresh_tokens_UserId] ON [imza_refresh_tokens] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_signature_evidences_ProcessDocumentId] ON [imza_signature_evidences] ([ProcessDocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_signature_evidences_ProcessId] ON [imza_signature_evidences] ([ProcessId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_signature_requests_ProcessDocumentId_CreatedAt] ON [imza_signature_requests] ([ProcessDocumentId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_signing_processes_CompanyId_CreatedAt] ON [imza_signing_processes] ([CompanyId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_signing_processes_CompanyId_Status] ON [imza_signing_processes] ([CompanyId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_signing_processes_EmployeeId] ON [imza_signing_processes] ([EmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_imza_signing_processes_TokenHash] ON [imza_signing_processes] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE INDEX [IX_imza_users_CompanyId] ON [imza_users] ([CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_imza_users_UserName] ON [imza_users] ([UserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202164955_Initial'
)
BEGIN
    INSERT INTO [imza___EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202164955_Initial', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202174518_PdfBelgeVeIslakImzaFotografi'
)
BEGIN
    ALTER TABLE [imza_process_files] ADD [CreatedById] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202174518_PdfBelgeVeIslakImzaFotografi'
)
BEGIN
    ALTER TABLE [imza_process_files] ADD [ProcessDocumentId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202174518_PdfBelgeVeIslakImzaFotografi'
)
BEGIN
    ALTER TABLE [imza_process_documents] ADD [Source] nvarchar(10) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202174518_PdfBelgeVeIslakImzaFotografi'
)
BEGIN
    ALTER TABLE [imza_document_versions] ADD [PageCount] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202174518_PdfBelgeVeIslakImzaFotografi'
)
BEGIN
    ALTER TABLE [imza_document_versions] ADD [PdfData] varbinary(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202174518_PdfBelgeVeIslakImzaFotografi'
)
BEGIN
    ALTER TABLE [imza_document_versions] ADD [PdfFileName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202174518_PdfBelgeVeIslakImzaFotografi'
)
BEGIN
    ALTER TABLE [imza_document_templates] ADD [Source] nvarchar(10) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202174518_PdfBelgeVeIslakImzaFotografi'
)
BEGIN
    CREATE INDEX [IX_imza_process_files_ProcessDocumentId_Kind] ON [imza_process_files] ([ProcessDocumentId], [Kind]);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202174518_PdfBelgeVeIslakImzaFotografi'
)
BEGIN
    INSERT INTO [imza___EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202174518_PdfBelgeVeIslakImzaFotografi', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202182708_RetHatirlatma'
)
BEGIN
    ALTER TABLE [imza_signing_processes] ADD [AutoReminderCount] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202182708_RetHatirlatma'
)
BEGIN
    ALTER TABLE [imza_signature_evidences] ADD [IsRejection] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202182708_RetHatirlatma'
)
BEGIN
    ALTER TABLE [imza_process_documents] ADD [RejectReason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202182708_RetHatirlatma'
)
BEGIN
    ALTER TABLE [imza_process_documents] ADD [RejectedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202182708_RetHatirlatma'
)
BEGIN
    ALTER TABLE [imza_companies] ADD [AutoReminders] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [imza___EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202182708_RetHatirlatma'
)
BEGIN
    INSERT INTO [imza___EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202182708_RetHatirlatma', N'10.0.14');
END;

COMMIT;
GO

