-- =============================================================================
-- Migration 002: Meter rollover/replacement, invoice lifecycle & system settings
-- =============================================================================

USE aqua_bill;

ALTER TABLE water_meters
  ADD COLUMN IF NOT EXISTS last_reading DECIMAL(12, 2) NOT NULL DEFAULT 0.00 AFTER initial_reading;

CREATE TABLE IF NOT EXISTS meter_replacements (
  id INT AUTO_INCREMENT PRIMARY KEY,
  customer_id INT NOT NULL,
  old_meter_id INT NOT NULL,
  new_meter_id INT NOT NULL,
  old_meter_final_reading DECIMAL(12, 2) NOT NULL DEFAULT 0.00,
  new_meter_initial_reading DECIMAL(12, 2) NOT NULL DEFAULT 0.00,
  replaced_at DATE NOT NULL,
  reason VARCHAR(255) NULL,
  performed_by INT NULL,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_replace_customer FOREIGN KEY (customer_id) REFERENCES customers(id),
  CONSTRAINT fk_replace_old_meter FOREIGN KEY (old_meter_id) REFERENCES water_meters(id),
  CONSTRAINT fk_replace_new_meter FOREIGN KEY (new_meter_id) REFERENCES water_meters(id),
  CONSTRAINT fk_replace_user FOREIGN KEY (performed_by) REFERENCES users(id)
) ENGINE=InnoDB;

ALTER TABLE meter_readings
  ADD COLUMN IF NOT EXISTS reading_type ENUM('normal', 'rollover', 'replacement', 'broken_estimate') NOT NULL DEFAULT 'normal' AFTER consumption,
  ADD COLUMN IF NOT EXISTS meter_max_scale DECIMAL(12, 2) NULL AFTER reading_type;

ALTER TABLE invoices
  MODIFY COLUMN status ENUM('draft', 'issued', 'unpaid', 'partial', 'paid', 'overdue', 'cancelled') NOT NULL DEFAULT 'issued';

CREATE TABLE IF NOT EXISTS system_settings (
  id INT AUTO_INCREMENT PRIMARY KEY,
  setting_key VARCHAR(80) NOT NULL UNIQUE,
  setting_value TEXT NOT NULL,
  updated_by INT NULL,
  updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_settings_user FOREIGN KEY (updated_by) REFERENCES users(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS activity_logs (
  id INT AUTO_INCREMENT PRIMARY KEY,
  actor_name VARCHAR(120) NOT NULL,
  action VARCHAR(255) NOT NULL,
  entity_type VARCHAR(50) NOT NULL,
  entity_id INT NULL,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;
