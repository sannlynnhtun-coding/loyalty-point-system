using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoyaltySystem.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddReconciliationSp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var sp = @"
CREATE OR ALTER PROCEDURE [dbo].[sp_ReconcileLoyaltyBalances]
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
            ";

            migrationBuilder.Sql(sp);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[sp_ReconcileLoyaltyBalances]");
        }
    }
}
