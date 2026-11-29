-- MySQL 8.0.13+ schema used by the EF Core model.

SET NAMES utf8mb4;
SET @OLD_TIME_ZONE = @@SESSION.time_zone;
SET SESSION time_zone = '+00:00';

CREATE DATABASE IF NOT EXISTS `loyalty_system`
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE `loyalty_system`;

CREATE TABLE IF NOT EXISTS `loyalty_systems` (
  `system_id` VARCHAR(50) NOT NULL,
  `display_name` VARCHAR(100) NOT NULL,
  `api_key` CHAR(36) DEFAULT (UUID()),
  `created_at` DATETIME(3) DEFAULT CURRENT_TIMESTAMP(3),
  `last_api_key_rotated_at` DATETIME(3) NULL,
  PRIMARY KEY (`system_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `admin_users` (
  `id` CHAR(36) NOT NULL DEFAULT (UUID()),
  `username` VARCHAR(100) NOT NULL,
  `password_hash` VARCHAR(500) NOT NULL,
  `role` VARCHAR(20) NOT NULL,
  `is_active` TINYINT(1) NOT NULL DEFAULT 1,
  `last_login_at` DATETIME(3) NULL,
  `created_at` DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  `updated_at` DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_admin_users_username` (`username`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `loyalty_accounts` (
  `id` CHAR(36) NOT NULL DEFAULT (UUID()),
  `system_id` VARCHAR(50) NULL,
  `external_user_id` VARCHAR(100) NOT NULL,
  `current_balance` INT DEFAULT 0,
  `lifetime_points` INT DEFAULT 0,
  `tier` VARCHAR(20) DEFAULT 'Bronze',
  `updated_at` DATETIME(3) DEFAULT CURRENT_TIMESTAMP(3),
  `mobile` VARCHAR(20) NULL,
  `email` VARCHAR(150) NULL,
  `full_name` VARCHAR(150) NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_user_per_system` (`system_id`, `external_user_id`),
  KEY `ix_loyalty_accounts_mobile` (`mobile`),
  KEY `ix_loyalty_accounts_email` (`email`),
  KEY `ix_loyalty_accounts_full_name` (`full_name`),
  CONSTRAINT `fk_loyalty_accounts_loyalty_systems`
    FOREIGN KEY (`system_id`) REFERENCES `loyalty_systems` (`system_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `loyalty_rewards` (
  `id` CHAR(36) NOT NULL DEFAULT (UUID()),
  `system_id` VARCHAR(50) NULL,
  `name` VARCHAR(100) NOT NULL,
  `description` LONGTEXT NULL,
  `point_cost` INT NOT NULL,
  `stock_quantity` INT DEFAULT 0,
  `is_active` TINYINT(1) DEFAULT 1,
  PRIMARY KEY (`id`),
  KEY `fk_loyalty_rewards_loyalty_systems` (`system_id`),
  CONSTRAINT `fk_loyalty_rewards_loyalty_systems`
    FOREIGN KEY (`system_id`) REFERENCES `loyalty_systems` (`system_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `loyalty_rules` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `system_id` VARCHAR(50) NULL,
  `event_key` VARCHAR(50) NOT NULL,
  `calculation_type` VARCHAR(20) NOT NULL,
  `value` DECIMAL(18, 2) NOT NULL,
  `is_active` TINYINT(1) DEFAULT 1,
  `description` VARCHAR(500) NULL,
  `status` VARCHAR(20) DEFAULT 'Draft',
  `published_at` DATETIME(3) NULL,
  `published_event_key` VARCHAR(50)
    GENERATED ALWAYS AS (
      CASE WHEN `status` = 'Published' THEN `event_key` ELSE NULL END
    ) STORED,
  PRIMARY KEY (`id`),
  KEY `ix_loyalty_rules_system_event` (`system_id`, `event_key`),
  UNIQUE KEY `uq_loyalty_rules_published` (`system_id`, `published_event_key`),
  CONSTRAINT `fk_loyalty_rules_loyalty_systems`
    FOREIGN KEY (`system_id`) REFERENCES `loyalty_systems` (`system_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `loyalty_ledger` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `account_id` CHAR(36) NULL,
  `point_delta` INT NOT NULL,
  `event_key` VARCHAR(50) NOT NULL,
  `reference_id` VARCHAR(100) NULL,
  `description` VARCHAR(255) NULL,
  `created_at` DATETIME(3) DEFAULT CURRENT_TIMESTAMP(3),
  `expiry_date` DATETIME(3) NULL,
  `remaining_points` INT DEFAULT 0,
  `is_expired` TINYINT(1) DEFAULT 0,
  `metadata` LONGTEXT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_ledger_reference` (`account_id`, `event_key`, `reference_id`),
  KEY `ix_ledger_account` (`account_id`),
  KEY `ix_ledger_expiry` (`expiry_date`, `point_delta`),
  CONSTRAINT `fk_loyalty_ledger_loyalty_accounts`
    FOREIGN KEY (`account_id`) REFERENCES `loyalty_accounts` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `loyalty_redemptions` (
  `id` CHAR(36) NOT NULL DEFAULT (UUID()),
  `account_id` CHAR(36) NULL,
  `reward_id` CHAR(36) NULL,
  `status` VARCHAR(20) DEFAULT 'Pending',
  `redeemed_at` DATETIME(3) DEFAULT CURRENT_TIMESTAMP(3),
  `notes` VARCHAR(500) NULL,
  `handled_by` VARCHAR(100) NULL,
  `handled_at` DATETIME(3) NULL,
  `cancel_reason` VARCHAR(500) NULL,
  `staff_note` VARCHAR(500) NULL,
  PRIMARY KEY (`id`),
  KEY `ix_loyalty_redemptions_handled_by` (`handled_by`),
  KEY `fk_loyalty_redemptions_loyalty_accounts` (`account_id`),
  KEY `fk_loyalty_redemptions_loyalty_rewards` (`reward_id`),
  CONSTRAINT `fk_loyalty_redemptions_loyalty_accounts`
    FOREIGN KEY (`account_id`) REFERENCES `loyalty_accounts` (`id`),
  CONSTRAINT `fk_loyalty_redemptions_loyalty_rewards`
    FOREIGN KEY (`reward_id`) REFERENCES `loyalty_rewards` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS `reward_stock_adjustments` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `reward_id` CHAR(36) NOT NULL,
  `quantity_delta` INT NOT NULL,
  `reason` VARCHAR(500) NOT NULL,
  `adjusted_by_admin_user_id` CHAR(36) NULL,
  `adjusted_at` DATETIME(3) NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
  PRIMARY KEY (`id`),
  KEY `ix_reward_stock_adjustments_reward_id` (`reward_id`),
  KEY `ix_reward_stock_adjustments_adjusted_at` (`adjusted_at`),
  KEY `fk_reward_stock_adjustments_admin_users` (`adjusted_by_admin_user_id`),
  CONSTRAINT `fk_reward_stock_adjustments_loyalty_rewards`
    FOREIGN KEY (`reward_id`) REFERENCES `loyalty_rewards` (`id`) ON DELETE CASCADE,
  CONSTRAINT `fk_reward_stock_adjustments_admin_users`
    FOREIGN KEY (`adjusted_by_admin_user_id`) REFERENCES `admin_users` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET SESSION time_zone = @OLD_TIME_ZONE;
