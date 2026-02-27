-- =============================================
-- Migration: Fix UQ_Ledger_Reference (Constraint/Index)
-- Description: Updates the unique integrity check to be "filtered", 
-- allowing multiple NULL ReferenceIds for the same user/event.
-- =============================================

-- 1. Try to drop it if it exists as a UNIQUE CONSTRAINT
IF EXISTS (SELECT 1 FROM sys.objects WHERE name = 'UQ_Ledger_Reference' AND type = 'UQ' AND parent_object_id = OBJECT_ID('LoyaltyLedger'))
BEGIN
    ALTER TABLE LoyaltyLedger DROP CONSTRAINT UQ_Ledger_Reference;
    PRINT 'Dropped existing UNIQUE CONSTRAINT UQ_Ledger_Reference.';
END
-- 2. Try to drop it if it exists as a standard INDEX
ELSE IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Ledger_Reference' AND object_id = OBJECT_ID('LoyaltyLedger'))
BEGIN
    DROP INDEX UQ_Ledger_Reference ON LoyaltyLedger;
    PRINT 'Dropped existing UNIQUE INDEX UQ_Ledger_Reference.';
END
GO

-- 3. Create the new FILTERED UNIQUE INDEX
-- SQL Server Unique Constraints do not support WHERE filters, 
-- so we use a Unique Index to achieve the same result.
CREATE UNIQUE INDEX UQ_Ledger_Reference
ON LoyaltyLedger (AccountId, EventKey, ReferenceId)
WHERE ReferenceId IS NOT NULL;
GO

PRINT 'Migration complete: UQ_Ledger_Reference is now a filtered index.';
GO
