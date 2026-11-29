-- Apply to an existing loyalty_system MySQL database before running the EF Core app.
-- Fresh databases created from setup/LoyaltySystem.schema.mysql.sql already include this column.

SET @notes_column_exists = (
    SELECT COUNT(*)
    FROM information_schema.columns
    WHERE table_schema = DATABASE()
      AND table_name = 'loyalty_redemptions'
      AND column_name = 'notes'
);

SET @add_notes_column_sql = IF(
    @notes_column_exists = 0,
    'ALTER TABLE `loyalty_redemptions` ADD COLUMN `notes` VARCHAR(500) NULL AFTER `redeemed_at`',
    'SELECT 1'
);

PREPARE add_notes_column_statement FROM @add_notes_column_sql;
EXECUTE add_notes_column_statement;
DEALLOCATE PREPARE add_notes_column_statement;
