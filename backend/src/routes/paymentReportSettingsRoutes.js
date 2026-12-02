const express = require('express');
const bcrypt = require('bcryptjs');
const store = require('../config/memoryStore');
const { isDbReady, getPool, withTransaction } = require('../config/db');
const { authenticate, authorize } = require('../middlewares/authMiddleware');
const { sendSuccess, AppError } = require('../utils/apiResponse');

const router = express.Router();

const ROLE_LABELS = {
  admin: 'Quản trị viên',
  staff: 'Nhân viên quản lý',
  reader: 'Nhân viên ghi chỉ số',
  accountant: 'Nhân viên kế toán',
  manager: 'Người quản lý',
};

const ROLE_IDS = { admin: 1, staff: 2, reader: 3, accountant: 4, manager: 5 };

// =============================================================================
// PAYMENTS
// =============================================================================
router.get('/payments', authenticate, async (req, res, next) => {
  try {
    if (isDbReady()) {
      const [rows] = await getPool().query(
        `SELECT p.*, p.payment_method AS method, DATE_FORMAT(p.paid_at, '%Y-%m-%d %H:%i') AS paid_at,
                i.invoice_code, c.full_name AS customer_name,
                COALESCE(u.full_name, 'Hệ thống') AS collector
         FROM payments p
         INNER JOIN invoices i ON i.id = p.invoice_id
         INNER JOIN customers c ON c.id = i.customer_id
         LEFT JOIN users u ON u.id = p.collected_by
         ORDER BY p.id DESC`
      );
      return sendSuccess(res, { message: 'Lấy lịch sử thanh toán thành công', data: rows });
    }
    return sendSuccess(res, { message: 'Lấy lịch sử thanh toán thành công', data: store.payments });
  } catch (err) {
    return next(err);
  }
});

router.post('/payments', authenticate, authorize('admin', 'accountant'), async (req, res, next) => {
  try {
    const { invoice_id, amount, method = 'bank_transfer', note = '' } = req.body || {};
    const payAmount = Number(amount);

    if (!invoice_id) throw new AppError('Vui lòng chọn hóa đơn cần thanh toán', 400, 'VALIDATION_ERROR');
    if (Number.isNaN(payAmount) || payAmount <= 0) {
      throw new AppError('Số tiền thanh toán phải lớn hơn 0', 400, 'VALIDATION_ERROR');
    }
    if (!['cash', 'bank_transfer'].includes(method)) {
      throw new AppError('Phương thức thanh toán không hợp lệ', 400, 'VALIDATION_ERROR');
    }

    if (isDbReady()) {
      const result = await withTransaction(async (conn) => {
        const [invRows] = await conn.query(
          `SELECT i.*, (i.total_amount - i.paid_amount) AS remaining_amount, c.full_name AS customer_name
           FROM invoices i INNER JOIN customers c ON c.id = i.customer_id
           WHERE i.id = ? FOR UPDATE`,
          [Number(invoice_id)]
        );
        const inv = invRows[0];
        if (!inv) throw new AppError('Không tìm thấy hóa đơn', 404, 'INVOICE_NOT_FOUND');
        if (inv.status === 'cancelled') throw new AppError('Không thể thanh toán hóa đơn đã hủy', 400, 'INVOICE_CANCELLED');
        if (inv.status === 'draft') throw new AppError('Hóa đơn nháp cần được phát hành trước khi thu tiền', 400, 'INVOICE_DRAFT');
        if (Number(inv.remaining_amount) <= 0 || inv.status === 'paid') {
          throw new AppError('Hóa đơn này đã được thanh toán đủ', 409, 'ALREADY_PAID');
        }
        if (payAmount > Number(inv.remaining_amount)) {
          throw new AppError(`Số tiền thanh toán vượt quá công nợ còn lại (${inv.remaining_amount})`, 400, 'OVERPAYMENT');
        }

        const txCode = `GD-${new Date().toISOString().slice(0, 7).replace('-', '')}-${String(Date.now()).slice(-4)}`;
        const [ins] = await conn.query(
          `INSERT INTO payments (transaction_code, invoice_id, amount, payment_method, collected_by, note)
           VALUES (?, ?, ?, ?, ?, ?)`,
          [txCode, inv.id, payAmount, method, req.user.id, note]
        );

        const newPaid = Number(inv.paid_amount) + payAmount;
        const remaining = Math.max(0, Number(inv.total_amount) - newPaid);
        const newStatus = remaining === 0 ? 'paid' : 'partial';
        await conn.query(`UPDATE invoices SET paid_amount = ?, status = ? WHERE id = ?`, [newPaid, newStatus, inv.id]);

        const payment = {
          id: ins.insertId,
          transaction_code: txCode,
          invoice_id: inv.id,
          invoice_code: inv.invoice_code,
          customer_name: inv.customer_name,
          amount: payAmount,
          method,
          paid_at: new Date().toISOString().slice(0, 16).replace('T', ' '),
          collector: req.user.fullName,
          note,
        };
        const updatedInvoice = { ...inv, paid_amount: newPaid, remaining_amount: remaining, status: newStatus };
        return { payment, invoice: updatedInvoice };
      });
      return sendSuccess(res, { statusCode: 201, message: 'Ghi nhận thanh toán thành công', data: result });
    }

    const inv = store.invoices.find((i) => i.id === Number(invoice_id));
    if (!inv) throw new AppError('Không tìm thấy hóa đơn', 404, 'INVOICE_NOT_FOUND');
    if (inv.status === 'cancelled') throw new AppError('Không thể thanh toán hóa đơn đã hủy', 400, 'INVOICE_CANCELLED');
    if (inv.status === 'draft') throw new AppError('Hóa đơn nháp cần được phát hành trước khi thu tiền', 400, 'INVOICE_DRAFT');
    if (Number(inv.remaining_amount) <= 0 || inv.status === 'paid') {
      throw new AppError('Hóa đơn này đã được thanh toán đủ', 409, 'ALREADY_PAID');
    }
    if (payAmount > Number(inv.remaining_amount)) {
      throw new AppError(`Số tiền thanh toán vượt quá công nợ còn lại (${inv.remaining_amount})`, 400, 'OVERPAYMENT');
    }

    inv.paid_amount = Number(inv.paid_amount) + payAmount;
    inv.remaining_amount = Math.max(0, Number(inv.total_amount) - inv.paid_amount);
    inv.status = inv.remaining_amount === 0 ? 'paid' : 'partial';

    const created = {
      id: Date.now(),
      transaction_code: `GD-202612-${String(store.payments.length + 1).padStart(3, '0')}`,
      invoice_id: inv.id,
      invoice_code: inv.invoice_code,
      customer_name: inv.customer_name,
      amount: payAmount,
      method,
      paid_at: new Date().toISOString().slice(0, 16).replace('T', ' '),
      collector: req.user.fullName,
      note,
    };
    store.payments.unshift(created);
    store.activityLogs.unshift({
      id: Date.now() + 1,
      actor: req.user.fullName,
      action: `Ghi nhận thanh toán ${payAmount} đ cho hóa đơn ${inv.invoice_code}`,
      type: 'payment',
      time: created.paid_at,
    });

    return sendSuccess(res, { statusCode: 201, message: 'Ghi nhận thanh toán thành công', data: { payment: created, invoice: inv } });
  } catch (err) {
    return next(err);
  }
});

// =============================================================================
// USERS (Admin RBAC)
// =============================================================================
router.get('/users', authenticate, authorize('admin', 'manager'), async (req, res, next) => {
  try {
    if (isDbReady()) {
      const [rows] = await getPool().query(
        `SELECT u.id, u.username, u.full_name, u.email, u.status,
                DATE_FORMAT(u.last_login, '%Y-%m-%d %H:%i') AS last_login,
                r.code AS role, r.name AS role_label
         FROM users u INNER JOIN roles r ON r.id = u.role_id ORDER BY u.id DESC`
      );
      return sendSuccess(res, { message: 'Lấy danh sách tài khoản thành công', data: rows });
    }
    const safeUsers = store.users.map(({ password_hash, ...rest }) => rest);
    return sendSuccess(res, { message: 'Lấy danh sách tài khoản thành công', data: safeUsers });
  } catch (err) {
    return next(err);
  }
});

router.post('/users', authenticate, authorize('admin'), async (req, res, next) => {
  try {
    const { username, full_name, email, role = 'staff', status = 'active', password = '123456' } = req.body || {};
    if (!username || !full_name || !email) {
      throw new AppError('Thiếu thông tin tài khoản bắt buộc', 400, 'VALIDATION_ERROR');
    }
    if (!ROLE_LABELS[role]) throw new AppError('Vai trò phân quyền không hợp lệ', 400, 'VALIDATION_ERROR');

    const hash = bcrypt.hashSync(String(password), 10);

    if (isDbReady()) {
      const [dup] = await getPool().query(`SELECT id FROM users WHERE username = ? OR email = ? LIMIT 1`, [
        username.trim(),
        email.trim(),
      ]);
      if (dup.length > 0) throw new AppError('Tên đăng nhập hoặc email đã tồn tại', 409, 'DUPLICATE_USER');

      const [ins] = await getPool().query(
        `INSERT INTO users (username, password_hash, full_name, email, role_id, status) VALUES (?, ?, ?, ?, ?, ?)`,
        [username.trim(), hash, full_name.trim(), email.trim(), ROLE_IDS[role], status]
      );
      return sendSuccess(res, {
        statusCode: 201,
        message: 'Tạo tài khoản thành công',
        data: {
          id: ins.insertId,
          username: username.trim(),
          full_name: full_name.trim(),
          email: email.trim(),
          role,
          role_label: ROLE_LABELS[role],
          status,
          last_login: 'Chưa đăng nhập',
        },
      });
    }

    if (store.users.some((u) => u.username.toLowerCase() === username.trim().toLowerCase())) {
      throw new AppError('Tên đăng nhập đã tồn tại', 409, 'DUPLICATE_USER');
    }
    const created = {
      id: Date.now(),
      username: username.trim(),
      password_hash: hash,
      full_name: full_name.trim(),
      email: email.trim(),
      role,
      role_id: ROLE_IDS[role],
      role_label: ROLE_LABELS[role],
      status,
      last_login: 'Chưa đăng nhập',
    };
    store.users.unshift(created);
    const { password_hash, ...safe } = created;
    return sendSuccess(res, { statusCode: 201, message: 'Tạo tài khoản thành công', data: safe });
  } catch (err) {
    return next(err);
  }
});

router.put('/users/:id', authenticate, authorize('admin'), async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    const { full_name, email, role, status } = req.body || {};

    if (isDbReady()) {
      const [exists] = await getPool().query(`SELECT id FROM users WHERE id = ?`, [id]);
      if (!exists[0]) throw new AppError('Không tìm thấy tài khoản', 404, 'NOT_FOUND');

      await getPool().query(
        `UPDATE users SET full_name = COALESCE(?, full_name), email = COALESCE(?, email),
         role_id = COALESCE(?, role_id), status = COALESCE(?, status) WHERE id = ?`,
        [full_name, email, role ? ROLE_IDS[role] : null, status, id]
      );
      const [rows] = await getPool().query(
        `SELECT u.id, u.username, u.full_name, u.email, u.status, r.code AS role, r.name AS role_label
         FROM users u INNER JOIN roles r ON r.id = u.role_id WHERE u.id = ?`,
        [id]
      );
      return sendSuccess(res, { message: 'Cập nhật tài khoản thành công', data: rows[0] });
    }

    const idx = store.users.findIndex((u) => u.id === id);
    if (idx === -1) throw new AppError('Không tìm thấy tài khoản', 404, 'NOT_FOUND');
    const nextRole = role || store.users[idx].role;
    store.users[idx] = {
      ...store.users[idx],
      ...(full_name ? { full_name } : {}),
      ...(email ? { email } : {}),
      ...(status ? { status } : {}),
      role: nextRole,
      role_id: ROLE_IDS[nextRole] || store.users[idx].role_id,
      role_label: ROLE_LABELS[nextRole] || store.users[idx].role_label,
    };
    const { password_hash, ...safe } = store.users[idx];
    return sendSuccess(res, { message: 'Cập nhật tài khoản thành công', data: safe });
  } catch (err) {
    return next(err);
  }
});

router.post('/users/:id/reset-password', authenticate, authorize('admin'), async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    const newPassword = req.body?.newPassword || '123456';
    if (String(newPassword).length < 4) {
      throw new AppError('Mật khẩu mới tối thiểu 4 ký tự', 400, 'VALIDATION_ERROR');
    }
    const hash = bcrypt.hashSync(String(newPassword), 10);

    if (isDbReady()) {
      const [r] = await getPool().query(`UPDATE users SET password_hash = ? WHERE id = ?`, [hash, id]);
      if (r.affectedRows === 0) throw new AppError('Không tìm thấy tài khoản', 404, 'NOT_FOUND');
      return sendSuccess(res, { message: 'Đặt lại mật khẩu thành công' });
    }

    const user = store.users.find((u) => u.id === id);
    if (!user) throw new AppError('Không tìm thấy tài khoản', 404, 'NOT_FOUND');
    user.password_hash = hash;
    return sendSuccess(res, { message: 'Đặt lại mật khẩu thành công' });
  } catch (err) {
    return next(err);
  }
});

// =============================================================================
// REPORTS & ANALYTICS (Real aggregated data from MySQL or memoryStore)
// =============================================================================
function computeAgingDays(dueDateStr) {
  if (!dueDateStr) return 0;
  const due = new Date(dueDateStr);
  const now = new Date();
  const diff = Math.floor((now.getTime() - due.getTime()) / (1000 * 60 * 60 * 24));
  return Math.max(0, diff);
}

async function fetchDatasetSnapshot() {
  if (!isDbReady()) {
    return {
      customers: store.customers,
      meters: store.meters,
      readings: store.readings,
      invoices: store.invoices,
      payments: store.payments,
      customerTypes: store.customerTypes,
      activityLogs: store.activityLogs,
    };
  }
  const pool = getPool();
  const [customers] = await pool.query(
    `SELECT c.*, c.customer_code AS code, ct.name AS customer_type_name FROM customers c LEFT JOIN customer_types ct ON ct.id = c.customer_type_id`
  );
  const [meters] = await pool.query(`SELECT *, meter_code AS code FROM water_meters`);
  const [readings] = await pool.query(
    `SELECT mr.*, bp.period_code AS period, wm.meter_code, c.full_name AS customer_name,
            (SELECT COUNT(*) FROM invoices i WHERE i.meter_reading_id = mr.id AND i.status != 'cancelled') AS inv_count
     FROM meter_readings mr
     INNER JOIN billing_periods bp ON bp.id = mr.billing_period_id
     INNER JOIN water_meters wm ON wm.id = mr.water_meter_id
     INNER JOIN customers c ON c.id = wm.customer_id`
  );
  const [invoices] = await pool.query(
    `SELECT i.*, (i.total_amount - i.paid_amount) AS remaining_amount,
            c.full_name AS customer_name, c.customer_type_id, ct.name AS customer_type_name,
            bp.period_code AS period
     FROM invoices i
     INNER JOIN customers c ON c.id = i.customer_id
     LEFT JOIN customer_types ct ON ct.id = c.customer_type_id
     LEFT JOIN billing_periods bp ON bp.id = i.billing_period_id
     ORDER BY i.id DESC`
  );
  const [payments] = await pool.query(`SELECT *, payment_method AS method FROM payments ORDER BY id DESC`);
  const [customerTypes] = await pool.query(`SELECT * FROM customer_types`);
  const [activityLogs] = await pool.query(
    `SELECT id, actor_name AS actor, action, entity_type AS type, DATE_FORMAT(created_at, '%Y-%m-%d %H:%i') AS time
     FROM activity_logs ORDER BY id DESC LIMIT 10`
  );

  return {
    customers,
    meters,
    readings: readings.map((r) => ({ ...r, invoiced: Boolean(r.inv_count) })),
    invoices,
    payments,
    customerTypes,
    activityLogs,
  };
}

router.get('/reports/dashboard', authenticate, async (req, res, next) => {
  try {
    const snap = await fetchDatasetSnapshot();
    const activeInvoices = snap.invoices.filter((i) => i.status !== 'cancelled');
    const totalRevenue = activeInvoices.reduce((s, i) => s + Number(i.total_amount), 0);
    const totalCollected = activeInvoices.reduce((s, i) => s + Number(i.paid_amount), 0);
    const totalDebt = activeInvoices.reduce((s, i) => s + Number(i.remaining_amount), 0);
    const totalConsumption = snap.readings.reduce((s, r) => s + Number(r.consumption), 0);

    const paidInvoices = activeInvoices.filter((i) => i.status === 'paid').length;
    const partialInvoices = activeInvoices.filter((i) => i.status === 'partial').length;
    const overdueInvoices = activeInvoices.filter((i) => i.status === 'overdue').length;
    const unpaidInvoices = activeInvoices.filter((i) => ['unpaid', 'issued', 'partial', 'overdue'].includes(i.status)).length;

    // Group by period for charts
    const periodMap = new Map();
    for (const inv of activeInvoices) {
      const p = inv.period || String(inv.issue_date).slice(0, 7);
      if (!periodMap.has(p)) periodMap.set(p, { period: p, revenue: 0, collected: 0, consumption: 0 });
      const entry = periodMap.get(p);
      entry.revenue += Number(inv.total_amount);
      entry.collected += Number(inv.paid_amount);
      entry.consumption += Number(inv.consumption);
    }
    const periodSeries = Array.from(periodMap.values()).sort((a, b) => a.period.localeCompare(b.period));

    // Customer type breakdown
    const groupMap = new Map();
    for (const ct of snap.customerTypes) {
      groupMap.set(ct.id, { group: ct.name, customers: 0, volume: 0, revenue: 0 });
    }
    for (const c of snap.customers) {
      if (groupMap.has(c.customer_type_id)) groupMap.get(c.customer_type_id).customers += 1;
    }
    for (const inv of activeInvoices) {
      if (groupMap.has(inv.customer_type_id)) {
        const g = groupMap.get(inv.customer_type_id);
        g.volume += Number(inv.consumption);
        g.revenue += Number(inv.total_amount);
      }
    }

    const topDebtors = activeInvoices
      .filter((i) => Number(i.remaining_amount) > 0)
      .sort((a, b) => Number(b.remaining_amount) - Number(a.remaining_amount))
      .slice(0, 5);

    const pendingReadings = snap.readings.filter((r) => !r.invoiced).slice(0, 5);

    return sendSuccess(res, {
      message: 'Lấy dữ liệu Dashboard thành công',
      data: {
        totalCustomers: snap.customers.length,
        totalMeters: snap.meters.length,
        activeMeters: snap.meters.filter((m) => m.status === 'active').length,
        totalRevenue,
        totalCollected,
        totalDebt,
        totalConsumption,
        paidInvoices,
        partialInvoices,
        overdueInvoices,
        unpaidInvoices,
        totalInvoices: activeInvoices.length,
        periodSeries,
        customerGroups: Array.from(groupMap.values()),
        recentInvoices: snap.invoices.slice(0, 5),
        topDebtors,
        pendingReadings,
        recentActivities: snap.activityLogs.slice(0, 6),
      },
    });
  } catch (err) {
    return next(err);
  }
});

router.get('/reports/analytics', authenticate, async (req, res, next) => {
  try {
    const { period = 'all', customer_type_id = 'all' } = req.query;
    const snap = await fetchDatasetSnapshot();

    let invoices = snap.invoices.filter((i) => i.status !== 'cancelled');
    if (period !== 'all') invoices = invoices.filter((i) => i.period === period);
    if (customer_type_id !== 'all') invoices = invoices.filter((i) => String(i.customer_type_id) === String(customer_type_id));

    const totalRevenue = invoices.reduce((s, i) => s + Number(i.total_amount), 0);
    const totalCollected = invoices.reduce((s, i) => s + Number(i.paid_amount), 0);
    const totalDebt = invoices.reduce((s, i) => s + Number(i.remaining_amount), 0);
    const totalConsumption = invoices.reduce((s, i) => s + Number(i.consumption), 0);

    // Debt aging buckets
    const aging = { current: 0, days1to15: 0, days16to30: 0, over30: 0 };
    const debtRows = invoices
      .filter((i) => Number(i.remaining_amount) > 0)
      .map((i) => {
        const overdueDays = computeAgingDays(i.due_date);
        const rem = Number(i.remaining_amount);
        if (overdueDays === 0) aging.current += rem;
        else if (overdueDays <= 15) aging.days1to15 += rem;
        else if (overdueDays <= 30) aging.days16to30 += rem;
        else aging.over30 += rem;
        return { ...i, overdue_days: overdueDays };
      });

    const periodMap = new Map();
    for (const inv of invoices) {
      const p = inv.period || 'Khác';
      if (!periodMap.has(p)) periodMap.set(p, { period: p, revenue: 0, collected: 0, consumption: 0 });
      const entry = periodMap.get(p);
      entry.revenue += Number(inv.total_amount);
      entry.collected += Number(inv.paid_amount);
      entry.consumption += Number(inv.consumption);
    }

    const groupMap = new Map();
    for (const ct of snap.customerTypes) {
      groupMap.set(ct.id, { group: ct.name, customers: 0, volume: 0, revenue: 0 });
    }
    for (const c of snap.customers) {
      if (groupMap.has(c.customer_type_id)) groupMap.get(c.customer_type_id).customers += 1;
    }
    for (const inv of invoices) {
      if (groupMap.has(inv.customer_type_id)) {
        const g = groupMap.get(inv.customer_type_id);
        g.volume += Number(inv.consumption);
        g.revenue += Number(inv.total_amount);
      }
    }

    return sendSuccess(res, {
      message: 'Lấy báo cáo phân tích thành công',
      data: {
        summary: { totalRevenue, totalCollected, totalDebt, totalConsumption, invoiceCount: invoices.length },
        periodSeries: Array.from(periodMap.values()).sort((a, b) => a.period.localeCompare(b.period)),
        customerGroups: Array.from(groupMap.values()),
        debtAging: aging,
        debtRows,
      },
    });
  } catch (err) {
    return next(err);
  }
});

// =============================================================================
// SYSTEM SETTINGS
// =============================================================================
router.get('/settings', authenticate, async (req, res, next) => {
  try {
    if (isDbReady()) {
      const [rows] = await getPool().query(`SELECT setting_key, setting_value FROM system_settings`);
      if (rows.length > 0) {
        const obj = { ...store.settings };
        for (const r of rows) {
          obj[r.setting_key] = ['defaultVat', 'defaultEnvFee', 'dueDays', 'anomalyThresholdMultiplier'].includes(r.setting_key)
            ? Number(r.setting_value)
            : r.setting_value;
        }
        return sendSuccess(res, { message: 'Lấy cấu hình hệ thống thành công', data: obj });
      }
    }
    return sendSuccess(res, { message: 'Lấy cấu hình hệ thống thành công', data: store.settings });
  } catch (err) {
    return next(err);
  }
});

router.put('/settings', authenticate, authorize('admin'), async (req, res, next) => {
  try {
    const allowedKeys = [
      'companyName',
      'taxCode',
      'hotline',
      'address',
      'defaultVat',
      'defaultEnvFee',
      'dueDays',
      'anomalyThresholdMultiplier',
    ];
    const updates = {};
    for (const key of allowedKeys) {
      if (req.body?.[key] !== undefined) {
        updates[key] = req.body[key];
      }
    }

    if (isDbReady()) {
      await withTransaction(async (conn) => {
        for (const [k, v] of Object.entries(updates)) {
          await conn.query(
            `INSERT INTO system_settings (setting_key, setting_value, updated_by)
             VALUES (?, ?, ?)
             ON DUPLICATE KEY UPDATE setting_value = VALUES(setting_value), updated_by = VALUES(updated_by)`,
            [k, String(v), req.user.id]
          );
        }
      });
    }

    store.settings = { ...store.settings, ...updates };
    return sendSuccess(res, { message: 'Lưu cấu hình hệ thống thành công', data: store.settings });
  } catch (err) {
    return next(err);
  }
});

module.exports = router;
