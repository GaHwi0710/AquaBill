-- =============================================================================
-- AquaBill – Water Billing & Management System
-- Database Schema (MySQL 8.0+)
-- =============================================================================

CREATE DATABASE IF NOT EXISTS aqua_bill
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE aqua_bill;

-- 1. Roles
CREATE TABLE IF NOT EXISTS roles (
  id INT AUTO_INCREMENT PRIMARY KEY,
  code VARCHAR(30) NOT NULL UNIQUE,
  name VARCHAR(100) NOT NULL,
  description VARCHAR(255) NULL
) ENGINE=InnoDB;

-- 2. Users
CREATE TABLE IF NOT EXISTS users (
  id INT AUTO_INCREMENT PRIMARY KEY,
  username VARCHAR(50) NOT NULL UNIQUE,
  password_hash VARCHAR(255) NOT NULL,
  full_name VARCHAR(120) NOT NULL,
  email VARCHAR(120) NOT NULL UNIQUE,
  role_id INT NOT NULL,
  status ENUM('active', 'inactive') NOT NULL DEFAULT 'active',
  last_login DATETIME NULL,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_users_role FOREIGN KEY (role_id) REFERENCES roles(id)
) ENGINE=InnoDB;

-- 3. Customer Types
CREATE TABLE IF NOT EXISTS customer_types (
  id INT AUTO_INCREMENT PRIMARY KEY,
  code VARCHAR(30) NOT NULL UNIQUE,
  name VARCHAR(100) NOT NULL,
  description VARCHAR(255) NULL
) ENGINE=InnoDB;

-- 4. Customers
CREATE TABLE IF NOT EXISTS customers (
  id INT AUTO_INCREMENT PRIMARY KEY,
  customer_code VARCHAR(30) NOT NULL UNIQUE,
  full_name VARCHAR(150) NOT NULL,
  phone VARCHAR(20) NOT NULL,
  email VARCHAR(120) NULL,
  address VARCHAR(255) NOT NULL,
  customer_type_id INT NOT NULL,
  registered_at DATE NOT NULL,
  status ENUM('active', 'inactive') NOT NULL DEFAULT 'active',
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_customers_type FOREIGN KEY (customer_type_id) REFERENCES customer_types(id)
) ENGINE=InnoDB;

-- 5. Water Meters
CREATE TABLE IF NOT EXISTS water_meters (
  id INT AUTO_INCREMENT PRIMARY KEY,
  meter_code VARCHAR(30) NOT NULL UNIQUE,
  serial_number VARCHAR(60) NOT NULL UNIQUE,
  customer_id INT NOT NULL,
  installed_at DATE NOT NULL,
  initial_reading DECIMAL(12, 2) NOT NULL DEFAULT 0.00,
  last_reading DECIMAL(12, 2) NOT NULL DEFAULT 0.00,
  status ENUM('active', 'broken', 'replaced', 'inactive') NOT NULL DEFAULT 'active',
  note VARCHAR(255) NULL,
  CONSTRAINT fk_meters_customer FOREIGN KEY (customer_id) REFERENCES customers(id)
) ENGINE=InnoDB;

-- 6. Meter Replacements History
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

-- 7. Billing Periods
CREATE TABLE IF NOT EXISTS billing_periods (
  id INT AUTO_INCREMENT PRIMARY KEY,
  period_code VARCHAR(20) NOT NULL UNIQUE,
  period_name VARCHAR(100) NOT NULL,
  start_date DATE NOT NULL,
  end_date DATE NOT NULL,
  status ENUM('open', 'closed') NOT NULL DEFAULT 'open'
) ENGINE=InnoDB;

-- 8. Meter Readings
CREATE TABLE IF NOT EXISTS meter_readings (
  id INT AUTO_INCREMENT PRIMARY KEY,
  water_meter_id INT NOT NULL,
  billing_period_id INT NOT NULL,
  previous_reading DECIMAL(12, 2) NOT NULL,
  current_reading DECIMAL(12, 2) NOT NULL,
  consumption DECIMAL(12, 2) NOT NULL,
  reading_type ENUM('normal', 'rollover', 'replacement', 'broken_estimate') NOT NULL DEFAULT 'normal',
  meter_max_scale DECIMAL(12, 2) NULL,
  reading_date DATE NOT NULL,
  recorded_by INT NULL,
  note VARCHAR(255) NULL,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT uq_meter_period UNIQUE (water_meter_id, billing_period_id),
  CONSTRAINT chk_reading_non_negative CHECK (previous_reading >= 0 AND current_reading >= 0 AND consumption >= 0),
  CONSTRAINT fk_readings_meter FOREIGN KEY (water_meter_id) REFERENCES water_meters(id),
  CONSTRAINT fk_readings_period FOREIGN KEY (billing_period_id) REFERENCES billing_periods(id),
  CONSTRAINT fk_readings_user FOREIGN KEY (recorded_by) REFERENCES users(id)
) ENGINE=InnoDB;

-- 9. Water Tariffs
CREATE TABLE IF NOT EXISTS water_tariffs (
  id INT AUTO_INCREMENT PRIMARY KEY,
  code VARCHAR(40) NOT NULL UNIQUE,
  name VARCHAR(150) NOT NULL,
  customer_type_id INT NOT NULL,
  tax_rate DECIMAL(5, 4) NOT NULL DEFAULT 0.0500,
  env_fee_rate DECIMAL(5, 4) NOT NULL DEFAULT 0.1000,
  effective_from DATE NOT NULL,
  effective_to DATE NULL,
  status ENUM('active', 'inactive') NOT NULL DEFAULT 'active',
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_tariffs_customer_type FOREIGN KEY (customer_type_id) REFERENCES customer_types(id)
) ENGINE=InnoDB;

-- 10. Tariff Tiers
CREATE TABLE IF NOT EXISTS tariff_tiers (
  id INT AUTO_INCREMENT PRIMARY KEY,
  tariff_id INT NOT NULL,
  tier_order INT NOT NULL,
  min_usage DECIMAL(12, 2) NOT NULL,
  max_usage DECIMAL(12, 2) NULL,
  unit_price DECIMAL(15, 2) NOT NULL,
  CONSTRAINT uq_tariff_tier_order UNIQUE (tariff_id, tier_order),
  CONSTRAINT fk_tiers_tariff FOREIGN KEY (tariff_id) REFERENCES water_tariffs(id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 11. Invoices
CREATE TABLE IF NOT EXISTS invoices (
  id INT AUTO_INCREMENT PRIMARY KEY,
  invoice_code VARCHAR(40) NOT NULL UNIQUE,
  customer_id INT NOT NULL,
  meter_reading_id INT NOT NULL,
  billing_period_id INT NOT NULL,
  tariff_id INT NOT NULL,
  previous_reading DECIMAL(12, 2) NOT NULL,
  current_reading DECIMAL(12, 2) NOT NULL,
  consumption DECIMAL(12, 2) NOT NULL,
  water_amount DECIMAL(15, 2) NOT NULL,
  tax_amount DECIMAL(15, 2) NOT NULL DEFAULT 0.00,
  env_fee_amount DECIMAL(15, 2) NOT NULL DEFAULT 0.00,
  total_amount DECIMAL(15, 2) NOT NULL,
  paid_amount DECIMAL(15, 2) NOT NULL DEFAULT 0.00,
  issue_date DATE NOT NULL,
  due_date DATE NULL,
  status ENUM('draft', 'issued', 'unpaid', 'partial', 'paid', 'overdue', 'cancelled') NOT NULL DEFAULT 'issued',
  note VARCHAR(255) NULL,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_invoices_customer FOREIGN KEY (customer_id) REFERENCES customers(id),
  CONSTRAINT fk_invoices_reading FOREIGN KEY (meter_reading_id) REFERENCES meter_readings(id),
  CONSTRAINT fk_invoices_period FOREIGN KEY (billing_period_id) REFERENCES billing_periods(id),
  CONSTRAINT fk_invoices_tariff FOREIGN KEY (tariff_id) REFERENCES water_tariffs(id)
) ENGINE=InnoDB;

-- 12. Invoice Details (Tier Breakdown)
CREATE TABLE IF NOT EXISTS invoice_details (
  id INT AUTO_INCREMENT PRIMARY KEY,
  invoice_id INT NOT NULL,
  tier_order INT NOT NULL,
  range_label VARCHAR(80) NOT NULL,
  quantity DECIMAL(12, 2) NOT NULL,
  unit_price DECIMAL(15, 2) NOT NULL,
  amount DECIMAL(15, 2) NOT NULL,
  CONSTRAINT fk_details_invoice FOREIGN KEY (invoice_id) REFERENCES invoices(id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 13. Payments
CREATE TABLE IF NOT EXISTS payments (
  id INT AUTO_INCREMENT PRIMARY KEY,
  transaction_code VARCHAR(40) NOT NULL UNIQUE,
  invoice_id INT NOT NULL,
  amount DECIMAL(15, 2) NOT NULL,
  payment_method ENUM('cash', 'bank_transfer') NOT NULL DEFAULT 'bank_transfer',
  paid_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  collected_by INT NULL,
  note VARCHAR(255) NULL,
  CONSTRAINT chk_payment_positive CHECK (amount > 0),
  CONSTRAINT fk_payments_invoice FOREIGN KEY (invoice_id) REFERENCES invoices(id),
  CONSTRAINT fk_payments_user FOREIGN KEY (collected_by) REFERENCES users(id)
) ENGINE=InnoDB;

-- 14. System Settings
CREATE TABLE IF NOT EXISTS system_settings (
  id INT AUTO_INCREMENT PRIMARY KEY,
  setting_key VARCHAR(80) NOT NULL UNIQUE,
  setting_value TEXT NOT NULL,
  updated_by INT NULL,
  updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  CONSTRAINT fk_settings_user FOREIGN KEY (updated_by) REFERENCES users(id)
) ENGINE=InnoDB;

-- 15. Activity Logs
CREATE TABLE IF NOT EXISTS activity_logs (
  id INT AUTO_INCREMENT PRIMARY KEY,
  actor_name VARCHAR(120) NOT NULL,
  action VARCHAR(255) NOT NULL,
  entity_type VARCHAR(50) NOT NULL,
  entity_id INT NULL,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;

-- Indexes for performance
CREATE INDEX idx_customers_phone ON customers(phone);
CREATE INDEX idx_customers_status ON customers(status, customer_type_id);
CREATE INDEX idx_meters_customer_status ON water_meters(customer_id, status);
CREATE INDEX idx_readings_period ON meter_readings(billing_period_id);
CREATE INDEX idx_invoices_status ON invoices(status);
CREATE INDEX idx_invoices_period ON invoices(billing_period_id);
CREATE INDEX idx_invoices_customer ON invoices(customer_id, issue_date);
CREATE INDEX idx_tariffs_active ON water_tariffs(customer_type_id, status, effective_from);
CREATE INDEX idx_payments_invoice ON payments(invoice_id);
