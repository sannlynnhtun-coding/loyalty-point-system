create table LoyaltySystems
(
    SystemId    nvarchar(50) collate SQL_Latin1_General_CP1_CI_AS  not null
        primary key,
    DisplayName nvarchar(100) collate SQL_Latin1_General_CP1_CI_AS not null,
    ApiKey      uniqueidentifier default newid(),
    CreatedAt   datetime2        default getdate()
)
go

create table LoyaltyAccounts
(
    Id             uniqueidentifier default newid()                   not null
        primary key,
    SystemId       nvarchar(50) collate SQL_Latin1_General_CP1_CI_AS
        references LoyaltySystems,
    ExternalUserId nvarchar(100) collate SQL_Latin1_General_CP1_CI_AS not null,
    CurrentBalance int              default 0,
    LifetimePoints int              default 0,
    Tier           nvarchar(20)     default 'Bronze' collate SQL_Latin1_General_CP1_CI_AS,
    UpdatedAt      datetime2        default getdate(),
    Mobile         nvarchar(20) collate SQL_Latin1_General_CP1_CI_AS,
    Email          nvarchar(150) collate SQL_Latin1_General_CP1_CI_AS,
    constraint UQ_UserPerSystem
        unique (SystemId, ExternalUserId)
)
go

create index IX_LoyaltyAccounts_Mobile
    on LoyaltyAccounts (Mobile)
go

create index IX_LoyaltyAccounts_Email
    on LoyaltyAccounts (Email)
go

create table LoyaltyLedger
(
    Id              bigint identity
        primary key,
    AccountId       uniqueidentifier
        references LoyaltyAccounts,
    PointDelta      int                                               not null,
    EventKey        nvarchar(50) collate SQL_Latin1_General_CP1_CI_AS not null,
    ReferenceId     nvarchar(100) collate SQL_Latin1_General_CP1_CI_AS,
    Description     nvarchar(255) collate SQL_Latin1_General_CP1_CI_AS,
    CreatedAt       datetime2 default getdate(),
    ExpiryDate      datetime2,
    RemainingPoints int       default 0,
    IsExpired       bit       default 0,
    Metadata        nvarchar(max) collate SQL_Latin1_General_CP1_CI_AS
)
go

create unique index UQ_Ledger_Reference
    on LoyaltyLedger (AccountId, EventKey, ReferenceId)
    where ReferenceId IS NOT NULL
go

create index IX_Ledger_Account
    on LoyaltyLedger (AccountId)
go

create index IX_Ledger_Expiry
    on LoyaltyLedger (ExpiryDate)
    where [PointDelta] > 0
go

create table LoyaltyRewards
(
    Id            uniqueidentifier default newid()                   not null
        primary key,
    SystemId      nvarchar(50) collate SQL_Latin1_General_CP1_CI_AS
        references LoyaltySystems,
    Name          nvarchar(100) collate SQL_Latin1_General_CP1_CI_AS not null,
    Description   nvarchar(max) collate SQL_Latin1_General_CP1_CI_AS,
    PointCost     int                                                not null,
    StockQuantity int              default 0,
    IsActive      bit              default 1
)
go

create table LoyaltyRedemptions
(
    Id         uniqueidentifier default newid() not null
        primary key,
    AccountId  uniqueidentifier
        references LoyaltyAccounts,
    RewardId   uniqueidentifier
        references LoyaltyRewards,
    Status     nvarchar(20)     default 'Pending' collate SQL_Latin1_General_CP1_CI_AS,
    RedeemedAt datetime2        default getdate(),
    Notes      nvarchar(500) collate SQL_Latin1_General_CP1_CI_AS
)
go

create table LoyaltyRules
(
    Id              int identity
        primary key,
    SystemId        nvarchar(50) collate SQL_Latin1_General_CP1_CI_AS
        references LoyaltySystems,
    EventKey        nvarchar(50) collate SQL_Latin1_General_CP1_CI_AS not null,
    CalculationType nvarchar(20) collate SQL_Latin1_General_CP1_CI_AS not null,
    Value           decimal(18, 2)                                    not null,
    IsActive        bit default 1,
    Description     nvarchar(500) collate SQL_Latin1_General_CP1_CI_AS,
    constraint UQ_SystemEvent
        unique (SystemId, EventKey)
)
go

CREATE   PROCEDURE [dbo].[sp_ReconcileLoyaltyBalances]
    @SystemId NVARCHAR(50) = NULL,
    @AutoRepair BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    -- ၁။ System အားလုံး၏ စာရင်းကို စစ်ဆေးပြီး ယာယီ Table တွင် သိမ်းဆည်းခြင်း
    SELECT
        s.DisplayName AS SystemName,
        a.SystemId,
        a.ExternalUserId,
        a.CurrentBalance AS StoredBalance,
        ISNULL(l.SumDelta, 0) AS LedgerBalance,
        (a.CurrentBalance - ISNULL(l.SumDelta, 0)) AS Difference,
        CASE
            WHEN a.CurrentBalance = ISNULL(l.SumDelta, 0) THEN N'✅ Balanced'
            ELSE N'❌ Mismatch'
        END AS [Status]
    INTO #FullReport
    FROM LoyaltyAccounts a
    JOIN LoyaltySystems s ON a.SystemId = s.SystemId
    LEFT JOIN (
        SELECT AccountId, SUM(PointDelta) AS SumDelta
        FROM LoyaltyLedger GROUP BY AccountId
    ) l ON a.Id = l.AccountId
    WHERE (@SystemId IS NULL OR a.SystemId = @SystemId);

    -- ၂။ Auto Repair Logic (Mismatch ရှိလျှင် ပြုပြင်ခြင်း)
    IF @AutoRepair = 1 AND EXISTS (SELECT 1 FROM #FullReport WHERE [Status] = N'❌ Mismatch')
    BEGIN
        BEGIN TRANSACTION;
        BEGIN TRY
            UPDATE a
            SET a.CurrentBalance = r.LedgerBalance, a.UpdatedAt = GETDATE()
            FROM LoyaltyAccounts a
            JOIN #FullReport r ON a.ExternalUserId = r.ExternalUserId AND a.SystemId = r.SystemId
            WHERE r.[Status] = N'❌ Mismatch';

            -- Audit Trail အတွက် Ledger တွင် မှတ်တမ်းသွင်းခြင်း
            INSERT INTO LoyaltyLedger (AccountId, PointDelta, EventKey, Description)
            SELECT a.Id, 0, 'SYSTEM_RECONCILE', 'Manual balance repair'
            FROM LoyaltyAccounts a
            JOIN #FullReport r ON a.ExternalUserId = r.ExternalUserId AND a.SystemId = r.SystemId
            WHERE r.[Status] = N'❌ Mismatch';

            COMMIT TRANSACTION;
            UPDATE #FullReport SET [Status] = N'🛠 Repaired', Difference = 0;
        END TRY
        BEGIN CATCH
            ROLLBACK TRANSACTION;
        END CATCH
    END

    -- ၃။ Result ထုတ်ပြခြင်း (Balanced ဖြစ်နေလျှင်လည်း System အားလုံးကို ပြမည်)
    SELECT * FROM #FullReport ORDER BY SystemId, ExternalUserId;

    DROP TABLE #FullReport;
END
go

