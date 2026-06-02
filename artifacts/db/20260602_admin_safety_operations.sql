SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;
GO

IF OBJECT_ID(N'dbo.AdminUsers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AdminUsers
    (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_AdminUsers PRIMARY KEY DEFAULT NEWID(),
        Username NVARCHAR(100) NOT NULL,
        PasswordHash NVARCHAR(500) NOT NULL,
        Role NVARCHAR(20) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_AdminUsers_IsActive DEFAULT (1),
        LastLoginAt DATETIME2 NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_AdminUsers_CreatedAt DEFAULT (GETUTCDATE()),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_AdminUsers_UpdatedAt DEFAULT (GETUTCDATE())
    );

    CREATE UNIQUE INDEX UQ_AdminUsers_Username ON dbo.AdminUsers(Username);
END;
GO

IF OBJECT_ID(N'dbo.RewardStockAdjustments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RewardStockAdjustments
    (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RewardStockAdjustments PRIMARY KEY,
        RewardId UNIQUEIDENTIFIER NOT NULL,
        QuantityDelta INT NOT NULL,
        Reason NVARCHAR(500) NOT NULL,
        AdjustedByAdminUserId UNIQUEIDENTIFIER NULL,
        AdjustedAt DATETIME2 NOT NULL CONSTRAINT DF_RewardStockAdjustments_AdjustedAt DEFAULT (GETUTCDATE())
    );

    ALTER TABLE dbo.RewardStockAdjustments
        ADD CONSTRAINT FK_RewardStockAdjustments_LoyaltyRewards
            FOREIGN KEY (RewardId) REFERENCES dbo.LoyaltyRewards(Id) ON DELETE CASCADE;

    ALTER TABLE dbo.RewardStockAdjustments
        ADD CONSTRAINT FK_RewardStockAdjustments_AdminUsers
            FOREIGN KEY (AdjustedByAdminUserId) REFERENCES dbo.AdminUsers(Id);

    CREATE INDEX IX_RewardStockAdjustments_RewardId ON dbo.RewardStockAdjustments(RewardId);
    CREATE INDEX IX_RewardStockAdjustments_AdjustedAt ON dbo.RewardStockAdjustments(AdjustedAt);
END;
GO

IF COL_LENGTH('dbo.LoyaltyRedemptions', 'HandledBy') IS NULL
BEGIN
    ALTER TABLE dbo.LoyaltyRedemptions ADD HandledBy NVARCHAR(100) NULL;
END;
GO

IF COL_LENGTH('dbo.LoyaltyRedemptions', 'HandledAt') IS NULL
BEGIN
    ALTER TABLE dbo.LoyaltyRedemptions ADD HandledAt DATETIME2 NULL;
END;
GO

IF COL_LENGTH('dbo.LoyaltyRedemptions', 'CancelReason') IS NULL
BEGIN
    ALTER TABLE dbo.LoyaltyRedemptions ADD CancelReason NVARCHAR(500) NULL;
END;
GO

IF COL_LENGTH('dbo.LoyaltyRedemptions', 'StaffNote') IS NULL
BEGIN
    ALTER TABLE dbo.LoyaltyRedemptions ADD StaffNote NVARCHAR(500) NULL;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_LoyaltyRedemptions_HandledBy'
      AND object_id = OBJECT_ID(N'dbo.LoyaltyRedemptions')
)
BEGIN
    CREATE INDEX IX_LoyaltyRedemptions_HandledBy ON dbo.LoyaltyRedemptions(HandledBy);
END;
GO

IF COL_LENGTH('dbo.LoyaltyRules', 'Status') IS NULL
BEGIN
    ALTER TABLE dbo.LoyaltyRules ADD Status NVARCHAR(20) NULL;
END;
GO

IF COL_LENGTH('dbo.LoyaltyRules', 'PublishedAt') IS NULL
BEGIN
    ALTER TABLE dbo.LoyaltyRules ADD PublishedAt DATETIME2 NULL;
END;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c
        ON c.object_id = dc.parent_object_id
       AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.LoyaltyRules')
      AND c.name = N'Status'
)
BEGIN
    DECLARE @StatusDefaultConstraint sysname;
    DECLARE @DropStatusDefaultSql NVARCHAR(MAX);

    SELECT @StatusDefaultConstraint = dc.name
    FROM sys.default_constraints dc
    INNER JOIN sys.columns c
        ON c.object_id = dc.parent_object_id
       AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.LoyaltyRules')
      AND c.name = N'Status';

    SET @DropStatusDefaultSql = N'ALTER TABLE dbo.LoyaltyRules DROP CONSTRAINT ' + QUOTENAME(@StatusDefaultConstraint);
    EXEC sp_executesql @DropStatusDefaultSql;
END;
GO

ALTER TABLE dbo.LoyaltyRules
    ADD CONSTRAINT DF_LoyaltyRules_Status DEFAULT ('Draft') FOR Status;
GO

UPDATE dbo.LoyaltyRules
SET Status =
    CASE
        WHEN ISNULL(IsActive, 0) = 1 THEN 'Published'
        WHEN Status IS NULL OR LTRIM(RTRIM(Status)) = '' THEN 'Draft'
        ELSE Status
    END,
    PublishedAt =
    CASE
        WHEN ISNULL(IsActive, 0) = 1 AND PublishedAt IS NULL THEN GETUTCDATE()
        ELSE PublishedAt
    END;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.key_constraints
    WHERE name = N'UQ_SystemEvent'
      AND parent_object_id = OBJECT_ID(N'dbo.LoyaltyRules')
)
BEGIN
    ALTER TABLE dbo.LoyaltyRules DROP CONSTRAINT UQ_SystemEvent;
END;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UQ_SystemEvent'
      AND object_id = OBJECT_ID(N'dbo.LoyaltyRules')
      AND is_unique_constraint = 0
)
BEGIN
    DROP INDEX UQ_SystemEvent ON dbo.LoyaltyRules;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_LoyaltyRules_SystemEvent'
      AND object_id = OBJECT_ID(N'dbo.LoyaltyRules')
)
BEGIN
    CREATE INDEX IX_LoyaltyRules_SystemEvent ON dbo.LoyaltyRules(SystemId, EventKey);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UQ_LoyaltyRules_Published'
      AND object_id = OBJECT_ID(N'dbo.LoyaltyRules')
)
BEGIN
    CREATE UNIQUE INDEX UQ_LoyaltyRules_Published
        ON dbo.LoyaltyRules(SystemId, EventKey)
        WHERE Status = 'Published';
END;
GO

IF COL_LENGTH('dbo.LoyaltySystems', 'LastApiKeyRotatedAt') IS NULL
BEGIN
    ALTER TABLE dbo.LoyaltySystems ADD LastApiKeyRotatedAt DATETIME2 NULL;
END;
GO

UPDATE dbo.LoyaltySystems
SET LastApiKeyRotatedAt = ISNULL(LastApiKeyRotatedAt, CreatedAt)
WHERE LastApiKeyRotatedAt IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.AdminUsers WHERE Username = N'admin')
BEGIN
    INSERT INTO dbo.AdminUsers (Username, PasswordHash, Role, IsActive)
    VALUES (N'admin', N'BOOTSTRAP_RESET_REQUIRED', N'Admin', 1);
END;
GO

IF XACT_STATE() = 1
BEGIN
    COMMIT TRANSACTION;
END
ELSE IF XACT_STATE() = -1
BEGIN
    ROLLBACK TRANSACTION;
END;
GO
