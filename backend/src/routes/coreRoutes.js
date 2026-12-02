const express = require('express');
const store = require('../config/memoryStore');
const { isDbReady, getPool, withTransaction } = require('../config/db');
const { sendSuccess, AppError } = require('../utils/apiResponse');

const router = express.Router();

const ROLE_LABELS = {
  admin: 'Quản trị viên',
  staff: 'Nhân viên quản lý',
  reader: 'Nhân viên ghi chỉ số',
  accountant: 'Nhân viên kế toán',
  manager: 'Người quản lý',
};

// --- AUTH ---
router.post('/auth/login', async (req, res, next) => {
  try {
    const { username } = req.body || {};
    if (!username || !String(username).trim()) {
      throw new AppError('Tên đăng nhập là bắt buộc', 400, 'VALIDATION_ERROR');
    }
    const uname = String(username).trim().toLowerCase();
    const found = store.users.find((u) => u.username.toLowerCase() === uname) || {
      id: 2,
      username: uname,
      full_name: uname === 'admin' ? 'Ngô Gia Huy' : 'Kiều Gia Huy',
      role: uname === 'admin' ? 'admin' : 'accountant',
      role_label: uname === 'admin' ? 'Quản trị viên' : 'Phó phụ trách kỹ thuật / Kế toán',
    };

    const initials = found.full_name
      .split(' ')
      .filter(Boolean)
      .slice(-2)
      .map((s) => s[0].toUpperCase())
      .join('');

    return sendSuccess(res, {
      message: 'Đăng nhập thành công',
      data: {
        token: `aquabill-demo-${found.username}`,
        user: {
          id: found.id,
          username: found.username,
          fullName: found.full_name,
          role: found.role,
          roleLabel: found.role_label,
          initials: initials || 'AB',
        },
      },
    });
  } catch (err) {
    return next(err);
  }
});

// --- CUSTOMERS ---
router.get('/customers', async (req, res, next) => {
  try {
    if (isDbReady()) {
      const [rows] = await getPool().query(
        `SELECT c.*, c.customer_code AS code, ct.name AS customer_type_name
         FROM customers c LEFT JOIN customer_types ct ON ct.id = c.customer_type_id
         ORDER BY c.id DESC`
      );
      return sendSuccess(res, { message: 'Lấy danh sách khách hàng thành công', data: rows });
    }
    return sendSuccess(res, { message: 'Lấy danh sách khách hàng thành công', data: store.customers });
  } catch (err) {
    return next(err);
  }
});

router.post('/customers', async (req, res, next) => {
  try {
    const { code, full_name, phone, email, address, customer_type_id, status = 'active' } = req.body;
    if (!code || !full_name || !phone || !address) {
      throw new AppError('Thiếu thông tin khách hàng bắt buộc', 400, 'VALIDATION_ERROR');
    }
    const typeName = store.customerTypes.find((t) => t.id === Number(customer_type_id))?.name || 'Hộ sinh hoạt';
    const registeredAt = new Date().toISOString().slice(0, 10);

    if (isDbReady()) {
      const [result] = await getPool().query(
        `INSERT INTO customers (customer_code, full_name, phone, email, address, customer_type_id, registered_at, status)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?)`,
        [code, full_name, phone, email || null, address, Number(customer_type_id), registeredAt, status]
      );
      return sendSuccess(res, {
        statusCode: 201,
        message: 'Thêm khách hàng thành công',
        data: { id: result.insertId, code, full_name, phone, email, address, customer_type_id: Number(customer_type_id), customer_type_name: typeName, registered_at: registeredAt, status },
      });
    }

    const created = {
      id: Date.now(),
      code,
      full_name,
      phone,
      email: email || '',
      address,
      customer_type_id: Number(customer_type_id),
      customer_type_name: typeName,
      registered_at: registeredAt,
      status,
    };
    store.customers.unshift(created);
    return sendSuccess(res, { statusCode: 201, message: 'Thêm khách hàng thành công', data: created });
  } catch (err) {
    return next(err);
  }
});

router.put('/customers/:id', async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    const { code, full_name, phone, email, address, customer_type_id, status } = req.body;
    const typeName = store.customerTypes.find((t) => t.id === Number(customer_type_id))?.name;

    if (isDbReady()) {
      await getPool().query(
        `UPDATE customers SET customer_code = COALESCE(?, customer_code), full_name = COALESCE(?, full_name),
         phone = COALESCE(?, phone), email = COALESCE(?, email), address = COALESCE(?, address),
         customer_type_id = COALESCE(?, customer_type_id), status = COALESCE(?, status) WHERE id = ?`,
        [code, full_name, phone, email, address, customer_type_id, status, id]
      );
      const [rows] = await getPool().query(`SELECT *, customer_code AS code FROM customers WHERE id = ?`, [id]);
      return sendSuccess(res, { message: 'Cập nhật khách hàng thành công', data: rows[0] });
    }

    const idx = store.customers.findIndex((c) => c.id === id);
    if (idx === -1) throw new AppError('Không tìm thấy khách hàng', 404, 'NOT_FOUND');
    store.customers[idx] = {
      ...store.customers[idx],
      ...req.body,
      ...(customer_type_id ? { customer_type_id: Number(customer_type_id) } : {}),
      ...(typeName ? { customer_type_name: typeName } : {}),
    };
    return sendSuccess(res, { message: 'Cập nhật khách hàng thành công', data: store.customers[idx] });
  } catch (err) {
    return next(err);
  }
});

// --- WATER METERS ---
router.get('/meters', async (req, res, next) => {
  try {
    if (isDbReady()) {
      const [rows] = await getPool().query(
        `SELECT wm.*, wm.meter_code AS code, c.full_name AS customer_name
         FROM water_meters wm LEFT JOIN customers c ON c.id = wm.customer_id ORDER BY wm.id DESC`
      );
      return sendSuccess(res, { message: 'Lấy danh sách đồng hồ thành công', data: rows });
    }
    return sendSuccess(res, { message: 'Lấy danh sách đồng hồ thành công', data: store.meters });
  } catch (err) {
    return next(err);
  }
});

router.post('/meters', async (req, res, next) => {
  try {
    const { code, serial_number, customer_id, installed_at, initial_reading = 0, status = 'active', note = '' } = req.body;
    const customerName = store.customers.find((c) => c.id === Number(customer_id))?.full_name || '';
    const created = {
      id: Date.now(),
      code,
      serial_number,
      customer_id: Number(customer_id),
      customer_name: customerName,
      installed_at,
      initial_reading: Number(initial_reading),
      last_reading: Number(initial_reading),
      status,
      note,
    };
    if (isDbReady()) {
      const [r] = await getPool().query(
        `INSERT INTO water_meters (meter_code, serial_number, customer_id, installed_at, initial_reading, status, note)
         VALUES (?, ?, ?, ?, ?, ?, ?)`,
        [code, serial_number, Number(customer_id), installed_at, Number(initial_reading), status, note]
      );
      created.id = r.insertId;
    } else {
      store.meters.unshift(created);
    }
    return sendSuccess(res, { statusCode: 201, message: 'Thêm đồng hồ thành công', data: created });
  } catch (err) {
    return next(err);
  }
});

router.put('/meters/:id', async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    const { code, serial_number, customer_id, installed_at, initial_reading, status, note } = req.body;
    const customerName = store.customers.find((c) => c.id === Number(customer_id))?.full_name;

    if (isDbReady()) {
      await getPool().query(
        `UPDATE water_meters SET meter_code = COALESCE(?, meter_code), serial_number = COALESCE(?, serial_number),
         customer_id = COALESCE(?, customer_id), installed_at = COALESCE(?, installed_at),
         initial_reading = COALESCE(?, initial_reading), status = COALESCE(?, status), note = COALESCE(?, note) WHERE id = ?`,
        [code, serial_number, customer_id, installed_at, initial_reading, status, note, id]
      );
      const [rows] = await getPool().query(`SELECT *, meter_code AS code FROM water_meters WHERE id = ?`, [id]);
      return sendSuccess(res, { message: 'Cập nhật đồng hồ thành công', data: rows[0] });
    }

    const idx = store.meters.findIndex((m) => m.id === id);
    if (idx === -1) throw new AppError('Không tìm thấy đồng hồ nước', 404, 'NOT_FOUND');
    store.meters[idx] = {
      ...store.meters[idx],
      ...req.body,
      ...(customer_id ? { customer_id: Number(customer_id) } : {}),
      ...(customerName ? { customer_name: customerName } : {}),
    };
    return sendSuccess(res, { message: 'Cập nhật đồng hồ thành công', data: store.meters[idx] });
  } catch (err) {
    return next(err);
  }
});

// --- METER READINGS ---
router.get('/readings', async (req, res, next) => {
  try {
    return sendSuccess(res, { message: 'Lấy danh sách chỉ số thành công', data: store.readings });
  } catch (err) {
    return next(err);
  }
});

router.post('/readings', async (req, res, next) => {
  try {
    const { period, meter_id, previous_reading, current_reading, reading_date, staff_name, note } = req.body;
    const prev = Number(previous_reading);
    const curr = Number(current_reading);
    if (prev < 0 || curr < prev) {
      throw new AppError('Chỉ số cuối kỳ phải lớn hơn hoặc bằng chỉ số đầu kỳ', 400, 'VALIDATION_ERROR');
    }
    const dup = store.readings.find((r) => r.meter_id === Number(meter_id) && r.period === period);
    if (dup) {
      throw new AppError(`Đồng hồ đã được ghi chỉ số trong kỳ ${period}`, 409, 'DUPLICATE_READING');
    }
    const meter = store.meters.find((m) => m.id === Number(meter_id));
    const customer = store.customers.find((c) => c.id === meter?.customer_id);
    const created = {
      id: Date.now(),
      period,
      billing_period_id: period === '12/2026' ? 2 : 1,
      meter_id: Number(meter_id),
      meter_code: meter?.code || '',
      customer_id: meter?.customer_id || 1,
      customer_name: meter?.customer_name || '',
      customer_type_id: customer?.customer_type_id || 1,
      previous_reading: prev,
      current_reading: curr,
      consumption: curr - prev,
      reading_date,
      staff_name: staff_name || 'Đinh Tiến Đạt',
      invoiced: false,
      note: note || '',
    };
    store.readings.unshift(created);
    if (meter) meter.last_reading = curr;
    return sendSuccess(res, { statusCode: 201, message: 'Ghi chỉ số thành công', data: created });
  } catch (err) {
    return next(err);
  }
});

router.put('/readings/:id', async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    const idx = store.readings.findIndex((r) => r.id === id);
    if (idx === -1) throw new AppError('Không tìm thấy bản ghi chỉ số', 404, 'NOT_FOUND');
    if (store.readings[idx].invoiced) {
      throw new AppError('Không thể sửa bản ghi chỉ số đã lập hóa đơn', 400, 'READING_INVOICED');
    }
    const prev = Number(req.body.previous_reading ?? store.readings[idx].previous_reading);
    const curr = Number(req.body.current_reading ?? store.readings[idx].current_reading);
    if (prev < 0 || curr < prev) {
      throw new AppError('Chỉ số cuối kỳ phải lớn hơn hoặc bằng chỉ số đầu kỳ', 400, 'VALIDATION_ERROR');
    }
    store.readings[idx] = {
      ...store.readings[idx],
      ...req.body,
      previous_reading: prev,
      current_reading: curr,
      consumption: curr - prev,
    };
    return sendSuccess(res, { message: 'Cập nhật chỉ số thành công', data: store.readings[idx] });
  } catch (err) {
    return next(err);
  }
});

router.delete('/readings/:id', async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    const idx = store.readings.findIndex((r) => r.id === id);
    if (idx === -1) throw new AppError('Không tìm thấy bản ghi chỉ số', 404, 'NOT_FOUND');
    if (store.readings[idx].invoiced) {
      throw new AppError('Không thể xóa bản ghi chỉ số đã lập hóa đơn', 400, 'READING_INVOICED');
    }
    const [removed] = store.readings.splice(idx, 1);
    return sendSuccess(res, { message: 'Đã xóa bản ghi chỉ số', data: removed });
  } catch (err) {
    return next(err);
  }
});

// --- PAYMENTS ---
router.get('/payments', async (req, res, next) => {
  try {
    return sendSuccess(res, { message: 'Lấy lịch sử thanh toán thành công', data: store.payments });
  } catch (err) {
    return next(err);
  }
});

router.post('/payments', async (req, res, next) => {
  try {
    const { invoice_id, amount, method = 'bank_transfer', note = '' } = req.body;
    const payAmount = Number(amount);
    const inv = store.invoices.find((i) => i.id === Number(invoice_id));
    if (!inv) throw new AppError('Không tìm thấy hóa đơn', 404, 'INVOICE_NOT_FOUND');
    if (payAmount <= 0 || payAmount > inv.remaining_amount) {
      throw new AppError('Số tiền thanh toán không hợp lệ', 400, 'VALIDATION_ERROR');
    }

    if (isDbReady()) {
      await withTransaction(async (conn) => {
        const txCode = `GD-202612-${String(Date.now()).slice(-4)}`;
        await conn.query(
          `INSERT INTO payments (transaction_code, invoice_id, amount, payment_method, note) VALUES (?, ?, ?, ?, ?)`,
          [txCode, inv.id, payAmount, method, note]
        );
        const newPaid = Number(inv.paid_amount) + payAmount;
        const newStatus = newPaid >= Number(inv.total_amount) ? 'paid' : 'partial';
        await conn.query(`UPDATE invoices SET paid_amount = ?, status = ? WHERE id = ?`, [newPaid, newStatus, inv.id]);
      });
    }

    inv.paid_amount += payAmount;
    inv.remaining_amount = Math.max(0, inv.total_amount - inv.paid_amount);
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
      collector: 'Kiều Gia Huy',
      note,
    };
    store.payments.unshift(created);
    return sendSuccess(res, { statusCode: 201, message: 'Ghi nhận thanh toán thành công', data: { payment: created, invoice: inv } });
  } catch (err) {
    return next(err);
  }
});

// --- USERS ---
router.get('/users', async (req, res) => {
  return sendSuccess(res, { message: 'Lấy danh sách tài khoản thành công', data: store.users });
});

router.post('/users', async (req, res, next) => {
  try {
    const { username, full_name, email, role = 'staff', status = 'active' } = req.body;
    if (!username || !full_name || !email) {
      throw new AppError('Thiếu thông tin tài khoản bắt buộc', 400, 'VALIDATION_ERROR');
    }
    const created = {
      id: Date.now(),
      username: username.trim(),
      full_name: full_name.trim(),
      email: email.trim(),
      role,
      role_label: ROLE_LABELS[role] || 'Nhân viên',
      status,
      last_login: 'Chưa đăng nhập',
    };
    store.users.unshift(created);
    return sendSuccess(res, { statusCode: 201, message: 'Tạo tài khoản thành công', data: created });
  } catch (err) {
    return next(err);
  }
});

router.put('/users/:id', async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    const idx = store.users.findIndex((u) => u.id === id);
    if (idx === -1) throw new AppError('Không tìm thấy tài khoản', 404, 'NOT_FOUND');
    const nextRole = req.body.role || store.users[idx].role;
    store.users[idx] = {
      ...store.users[idx],
      ...req.body,
      role: nextRole,
      role_label: ROLE_LABELS[nextRole] || store.users[idx].role_label,
    };
    return sendSuccess(res, { message: 'Cập nhật tài khoản thành công', data: store.users[idx] });
  } catch (err) {
    return next(err);
  }
});

// --- REPORTS ---
router.get('/reports/dashboard', async (req, res) => {
  const totalCustomers = store.customers.length;
  const totalMeters = store.meters.length;
  const activeMeters = store.meters.filter((m) => m.status === 'active').length;
  const totalCollected = store.invoices.reduce((sum, i) => sum + Number(i.paid_amount), 0);
  const totalDebt = store.invoices
    .filter((i) => i.status !== 'cancelled')
    .reduce((sum, i) => sum + Number(i.remaining_amount), 0);
  const totalConsumption = store.readings.reduce((sum, r) => sum + Number(r.consumption), 0);
  const paidInvoices = store.invoices.filter((i) => i.status === 'paid').length;
  const partialInvoices = store.invoices.filter((i) => i.status === 'partial').length;
  const unpaidInvoices = store.invoices.filter((i) => ['unpaid', 'overdue'].includes(i.status)).length;

  return sendSuccess(res, {
    message: 'Lấy dữ liệu Dashboard thành công',
    data: {
      totalCustomers,
      totalMeters,
      activeMeters,
      totalCollected,
      totalDebt,
      totalConsumption,
      paidInvoices,
      partialInvoices,
      unpaidInvoices,
      totalInvoices: store.invoices.length,
      recentInvoices: store.invoices.slice(0, 5),
    },
  });
});

module.exports = router;
