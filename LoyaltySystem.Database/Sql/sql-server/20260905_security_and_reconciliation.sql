/*
  Apply after 20260602_admin_safety_operations.sql.
  The legacy LoyaltySystems.Password field was never used to authenticate
  requests. Clear its plaintext values; integrations now authenticate with
  x-system-id and x-api-key.
*/
SET XACT_ABORT ON;
GO

IF COL_LENGTH(N'dbo.LoyaltySystems', N'Password') IS NOT NULL
BEGIN
    EXEC(N'UPDATE dbo.LoyaltySystems SET Password = NULL WHERE Password IS NOT NULL;');
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ReconcileLoyaltyBalances
    @SystemId NVARCHAR(50) = NULL,
    @AutoRepair BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT
        systemRow.DisplayName AS SystemName,
        account.SystemId,
        account.ExternalUserId,
        ISNULL(account.CurrentBalance, 0) AS StoredBalance,
        ISNULL(ledger.SumDelta, 0) AS LedgerBalance,
        ISNULL(account.CurrentBalance, 0) - ISNULL(ledger.SumDelta, 0) AS Difference,
        CASE
            WHEN ISNULL(account.CurrentBalance, 0) = ISNULL(ledger.SumDelta, 0) THEN N'Balanced'
            ELSE N'Mismatch'
        END AS Status
    INTO #ReconciliationReport
    FROM dbo.LoyaltyAccounts AS account
    INNER JOIN dbo.LoyaltySystems AS systemRow ON systemRow.SystemId = account.SystemId
    LEFT JOIN
    (
        SELECT AccountId, SUM(PointDelta) AS SumDelta
        FROM dbo.LoyaltyLedger
        GROUP BY AccountId
    ) AS ledger ON ledger.AccountId = account.Id
    WHERE @SystemId IS NULL OR account.SystemId = @SystemId;

    IF @AutoRepair = 1 AND EXISTS (SELECT 1 FROM #ReconciliationReport WHERE Status = N'Mismatch')
    BEGIN
        BEGIN TRANSACTION;

        UPDATE account
        SET CurrentBalance = report.LedgerBalance,
            UpdatedAt = SYSUTCDATETIME()
        FROM dbo.LoyaltyAccounts AS account
        INNER JOIN #ReconciliationReport AS report
            ON report.SystemId = account.SystemId
           AND report.ExternalUserId = account.ExternalUserId
        WHERE report.Status = N'Mismatch';

        INSERT INTO dbo.LoyaltyLedger (AccountId, PointDelta, EventKey, Description)
        SELECT account.Id, 0, N'SYSTEM_RECONCILE', N'Balance repaired from ledger total.'
        FROM dbo.LoyaltyAccounts AS account
        INNER JOIN #ReconciliationReport AS report
            ON report.SystemId = account.SystemId
           AND report.ExternalUserId = account.ExternalUserId
        WHERE report.Status = N'Mismatch';

        COMMIT TRANSACTION;

        UPDATE #ReconciliationReport
        SET Difference = 0,
            Status = N'Repaired'
        WHERE Status = N'Mismatch';
    END;

    SELECT SystemName, SystemId, ExternalUserId, StoredBalance, LedgerBalance, Difference, Status
    FROM #ReconciliationReport
    ORDER BY SystemId, ExternalUserId;
END;
GO
