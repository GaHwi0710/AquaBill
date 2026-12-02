const express = require('express');
const store = require('../config/memoryStore');
const { isDbReady, getPool, withTransaction } = require('../config/db');
const { authenticate, authorize } = require('../middlewares/authMiddleware');
const { sendSuccess, AppError } = require('../utils/apiResponse');

const router = express.Router();

function logActivity(actorName, action, entityType, entityId = null) {
  if (isDbReady()) {
    getPool()
      .query(`INSERT INTO activity_logs (actor_name, action, entity_type, entity_id) VALUES (?, ?, ?, ?)`, [
        actorName,
        action,
        entityType,
        entityId,
      ])
      .catch(() => {});
  } else {
    store.activityLogs.unshift({
      id: Date.now(),
      actor: actorName,
      action,
      type: entityType,
      time: new Date().toISOString().slice(0, 16).replace('T', ' '),
    });
    if (store.activityLogs.length > 30) store.activityLogs.length = 30;
  }
}

// =============================================================================
// CUSTOMERS
// =============================================================================
router.get('/customers', authenticate, async (req, res, next) => {
  try {
    if (isDbReady()) {
      const [rows] = await getPool().query(
        `SELECT c.*, c.customer_code AS code, ct.name AS customer_type_name
         FROM customers c
         LEFT JOIN customer_types ct ON ct.id = c.customer_type_id
         ORDER BY c.id DESC`
      );
      return sendSuccess(res, { message: 'Lấy danh sách khách hàng thành công', data: rows });
    }
    return sendSuccess(res, { message: 'Lấy danh sách khách hàng thành công', data: store.customers });
  } catch (err) {
    return next(err);
  }
});

router.get('/customers/:id', authenticate, async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    if (isDbReady()) {
      const [custRows] = await getPool().query(
        `SELECT c.*, c.customer_code AS code, ct.name AS customer_type_name
         FROM customers c LEFT JOIN customer_types ct ON ct.id = c.customer_type_id
         WHERE c.id = ?`,
        [id]
      );
      if (!custRows[0]) throw new AppError('Không tìm thấy khách hàng', 404, 'NOT_FOUND');

      const [meters] = await getPool().query(
        `SELECT *, meter_code AS code FROM water_meters WHERE customer_id = ? ORDER BY id DESC`,
        [id]
      );
      const [invoices] = await getPool().query(
        `SELECT i.*, (i.total_amount - i.paid_amount) AS remaining_amount, bp.period_code AS period
         FROM invoices i LEFT JOIN billing_periods bp ON bp.id = i.billing_period_id
         WHERE i.customer_id = ? ORDER BY i.id DESC`,
        [id]
      );
      const [payments] = await getPool().query(
        `SELECT p.*, p.payment_method AS method, i.invoice_code
         FROM payments p INNER JOIN invoices i ON i.id = p.invoice_id
         WHERE i.customer_id = ? ORDER BY p.id DESC`,
        [id]
      );
      return sendSuccess(res, {
        message: 'Lấy hồ sơ khách hàng thành công',
        data: { ...custRows[0], meters, invoices, payments },
      });
    }

    const customer = store.customers.find((c) => c.id === id);
    if (!customer) throw new AppError('Không tìm thấy khách hàng', 404, 'NOT_FOUND');
    const meters = store.meters.filter((m) => m.customer_id === id);
    const invoices = store.invoices.filter((i) => i.customer_id === id);
    const invIds = new Set(invoices.map((i) => i.id));
    const payments = store.payments.filter((p) => invIds.has(p.invoice_id));

    return sendSuccess(res, {
      message: 'Lấy hồ sơ khách hàng thành công',
      data: { ...customer, meters, invoices, payments },
    });
  } catch (err) {
    return next(err);
  }
});

router.post('/customers', authenticate, authorize('admin', 'staff'), async (req, res, next) => {
  try {
    const { code, full_name, phone, email, address, customer_type_id = 1, status = 'active' } = req.body || {};
    if (!code || !String(code).trim() || !full_name || !String(full_name).trim() || !phone || !address) {
      throw new AppError('Thiếu thông tin khách hàng bắt buộc', 400, 'VALIDATION_ERROR');
    }
    if (!/^[0-9]{9,11}$/.test(String(phone).trim())) {
      throw new AppError('Số điện thoại phải gồm 9–11 chữ số', 400, 'VALIDATION_ERROR');
    }

    const trimmedCode = String(code).trim();
    const typeId = Number(customer_type_id);
    const typeName = store.customerTypes.find((t) => t.id === typeId)?.name || 'Hộ sinh hoạt';
    const registeredAt = new Date().toISOString().slice(0, 10);

    if (isDbReady()) {
      const [dup] = await getPool().query(`SELECT id FROM customers WHERE customer_code = ? LIMIT 1`, [trimmedCode]);
      if (dup.length > 0) throw new AppError(`Mã khách hàng ${trimmedCode} đã tồn tại`, 409, 'DUPLICATE_CUSTOMER_CODE');

      const [result] = await getPool().query(
        `INSERT INTO customers (customer_code, full_name, phone, email, address, customer_type_id, registered_at, status)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?)`,
        [trimmedCode, full_name.trim(), phone.trim(), email || null, address.trim(), typeId, registeredAt, status]
      );
      logActivity(req.user.fullName, `Thêm khách hàng mới ${full_name.trim()} (${trimmedCode})`, 'customer', result.insertId);
      return sendSuccess(res, {
        statusCode: 201,
        message: 'Thêm khách hàng thành công',
        data: {
          id: result.insertId,
          code: trimmedCode,
          full_name: full_name.trim(),
          phone: phone.trim(),
          email: email || '',
          address: address.trim(),
          customer_type_id: typeId,
          customer_type_name: typeName,
          registered_at: registeredAt,
          status,
        },
      });
    }

    if (store.customers.some((c) => c.code.toLowerCase() === trimmedCode.toLowerCase())) {
      throw new AppError(`Mã khách hàng ${trimmedCode} đã tồn tại`, 409, 'DUPLICATE_CUSTOMER_CODE');
    }

    const created = {
      id: Date.now(),
      code: trimmedCode,
      full_name: full_name.trim(),
      phone: phone.trim(),
      email: email || '',
      address: address.trim(),
      customer_type_id: typeId,
      customer_type_name: typeName,
      registered_at: registeredAt,
      status,
    };
    store.customers.unshift(created);
    logActivity(req.user.fullName, `Thêm khách hàng mới ${created.full_name} (${created.code})`, 'customer', created.id);
    return sendSuccess(res, { statusCode: 201, message: 'Thêm khách hàng thành công', data: created });
  } catch (err) {
    return next(err);
  }
});

router.put('/customers/:id', authenticate, authorize('admin', 'staff'), async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    const { code, full_name, phone, email, address, customer_type_id, status } = req.body || {};
    if (phone !== undefined && !/^[0-9]{9,11}$/.test(String(phone).trim())) {
      throw new AppError('Số điện thoại phải gồm 9–11 chữ số', 400, 'VALIDATION_ERROR');
    }
    const typeName = customer_type_id
      ? store.customerTypes.find((t) => t.id === Number(customer_type_id))?.name
      : undefined;

    if (isDbReady()) {
      const [exists] = await getPool().query(`SELECT id FROM customers WHERE id = ?`, [id]);
      if (exists.length === 0) throw new AppError('Không tìm thấy khách hàng', 404, 'NOT_FOUND');

      await getPool().query(
        `UPDATE customers SET customer_code = COALESCE(?, customer_code), full_name = COALESCE(?, full_name),
         phone = COALESCE(?, phone), email = COALESCE(?, email), address = COALESCE(?, address),
         customer_type_id = COALESCE(?, customer_type_id), status = COALESCE(?, status) WHERE id = ?`,
        [code, full_name, phone, email, address, customer_type_id, status, id]
      );
      const [rows] = await getPool().query(
        `SELECT c.*, c.customer_code AS code, ct.name AS customer_type_name
         FROM customers c LEFT JOIN customer_types ct ON ct.id = c.customer_type_id WHERE c.id = ?`,
        [id]
      );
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

router.delete('/customers/:id', authenticate, authorize('admin', 'staff'), async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    if (isDbReady()) {
      const [exists] = await getPool().query(`SELECT id FROM customers WHERE id = ?`, [id]);
      if (exists.length === 0) throw new AppError('Không tìm thấy khách hàng', 404, 'NOT_FOUND');
      await getPool().query(`UPDATE customers SET status = 'inactive' WHERE id = ?`, [id]);
      const [rows] = await getPool().query(`SELECT *, customer_code AS code FROM customers WHERE id = ?`, [id]);
      return sendSuccess(res, { message: 'Ngừng hoạt động khách hàng thành công', data: rows[0] });
    }
    const idx = store.customers.findIndex((c) => c.id === id);
    if (idx === -1) throw new AppError('Không tìm thấy khách hàng', 404, 'NOT_FOUND');
    store.customers[idx].status = 'inactive';
    return sendSuccess(res, { message: 'Ngừng hoạt động khách hàng thành công', data: store.customers[idx] });
  } catch (err) {
    return next(err);
  }
});

// =============================================================================
// WATER METERS & REPLACEMENT
// =============================================================================
router.get('/meters', authenticate, async (req, res, next) => {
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

router.get('/meters/:id', authenticate, async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    if (isDbReady()) {
      const [rows] = await getPool().query(
        `SELECT wm.*, wm.meter_code AS code, c.full_name AS customer_name
         FROM water_meters wm LEFT JOIN customers c ON c.id = wm.customer_id WHERE wm.id = ?`,
        [id]
      );
      if (!rows[0]) throw new AppError('Không tìm thấy đồng hồ nước', 404, 'NOT_FOUND');
      const [replacements] = await getPool().query(
        `SELECT mr.*, om.meter_code AS old_meter_code, nm.meter_code AS new_meter_code
         FROM meter_replacements mr
         LEFT JOIN water_meters om ON om.id = mr.old_meter_id
         LEFT JOIN water_meters nm ON nm.id = mr.new_meter_id
         WHERE mr.old_meter_id = ? OR mr.new_meter_id = ?
         ORDER BY mr.id DESC`,
        [id, id]
      );
      const [readings] = await getPool().query(
        `SELECT mr.*, bp.period_code AS period
         FROM meter_readings mr LEFT JOIN billing_periods bp ON bp.id = mr.billing_period_id
         WHERE mr.water_meter_id = ? ORDER BY mr.id DESC`,
        [id]
      );
      return sendSuccess(res, { message: 'Chi tiết đồng hồ', data: { ...rows[0], replacements, readings } });
    }
    const meter = store.meters.find((m) => m.id === id);
    if (!meter) throw new AppError('Không tìm thấy đồng hồ nước', 404, 'NOT_FOUND');
    const replacements = store.meterReplacements.filter((r) => r.old_meter_id === id || r.new_meter_id === id);
    const readings = store.readings.filter((r) => r.meter_id === id);
    return sendSuccess(res, { message: 'Chi tiết đồng hồ', data: { ...meter, replacements, readings } });
  } catch (err) {
    return next(err);
  }
});

router.post('/meters', authenticate, authorize('admin', 'staff'), async (req, res, next) => {
  try {
    const { code, serial_number, customer_id, installed_at, initial_reading = 0, status = 'active', note = '' } = req.body || {};
    if (!code || !serial_number || !customer_id) {
      throw new AppError('Mã đồng hồ, số serial và khách hàng là bắt buộc', 400, 'VALIDATION_ERROR');
    }
    if (Number(initial_reading) < 0) {
      throw new AppError('Chỉ số ban đầu không được âm', 400, 'VALIDATION_ERROR');
    }

    if (isDbReady()) {
      const [dup] = await getPool().query(
        `SELECT id FROM water_meters WHERE meter_code = ? OR serial_number = ? LIMIT 1`,
        [code.trim(), serial_number.trim()]
      );
      if (dup.length > 0) throw new AppError('Mã đồng hồ hoặc số serial đã tồn tại', 409, 'DUPLICATE_METER');

      const [cust] = await getPool().query(`SELECT full_name FROM customers WHERE id = ?`, [Number(customer_id)]);
      if (!cust[0]) throw new AppError('Khách hàng không tồn tại', 404, 'CUSTOMER_NOT_FOUND');

      const [r] = await getPool().query(
        `INSERT INTO water_meters (meter_code, serial_number, customer_id, installed_at, initial_reading, last_reading, status, note)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?)`,
        [code.trim(), serial_number.trim(), Number(customer_id), installed_at, Number(initial_reading), Number(initial_reading), status, note]
      );
      const created = {
        id: r.insertId,
        code: code.trim(),
        serial_number: serial_number.trim(),
        customer_id: Number(customer_id),
        customer_name: cust[0].full_name,
        installed_at,
        initial_reading: Number(initial_reading),
        last_reading: Number(initial_reading),
        status,
        note,
      };
      logActivity(req.user.fullName, `Lắp đặt đồng hồ ${created.code} cho ${cust[0].full_name}`, 'meter', created.id);
      return sendSuccess(res, { statusCode: 201, message: 'Thêm đồng hồ thành công', data: created });
    }

    if (store.meters.some((m) => m.code === code.trim() || m.serial_number === serial_number.trim())) {
      throw new AppError('Mã đồng hồ hoặc số serial đã tồn tại', 409, 'DUPLICATE_METER');
    }
    const customer = store.customers.find((c) => c.id === Number(customer_id));
    if (!customer) throw new AppError('Khách hàng không tồn tại', 404, 'CUSTOMER_NOT_FOUND');

    const created = {
      id: Date.now(),
      code: code.trim(),
      serial_number: serial_number.trim(),
      customer_id: Number(customer_id),
      customer_name: customer.full_name,
      installed_at,
      initial_reading: Number(initial_reading),
      last_reading: Number(initial_reading),
      status,
      note,
    };
    store.meters.unshift(created);
    logActivity(req.user.fullName, `Lắp đặt đồng hồ ${created.code} cho ${customer.full_name}`, 'meter', created.id);
    return sendSuccess(res, { statusCode: 201, message: 'Thêm đồng hồ thành công', data: created });
  } catch (err) {
    return next(err);
  }
});

router.put('/meters/:id', authenticate, authorize('admin', 'staff'), async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    const { code, serial_number, customer_id, installed_at, initial_reading, status, note } = req.body || {};

    if (isDbReady()) {
      const [exists] = await getPool().query(`SELECT id FROM water_meters WHERE id = ?`, [id]);
      if (!exists[0]) throw new AppError('Không tìm thấy đồng hồ nước', 404, 'NOT_FOUND');

      await getPool().query(
        `UPDATE water_meters SET meter_code = COALESCE(?, meter_code), serial_number = COALESCE(?, serial_number),
         customer_id = COALESCE(?, customer_id), installed_at = COALESCE(?, installed_at),
         initial_reading = COALESCE(?, initial_reading), status = COALESCE(?, status), note = COALESCE(?, note) WHERE id = ?`,
        [code, serial_number, customer_id, installed_at, initial_reading, status, note, id]
      );
      const [rows] = await getPool().query(
        `SELECT wm.*, wm.meter_code AS code, c.full_name AS customer_name
         FROM water_meters wm LEFT JOIN customers c ON c.id = wm.customer_id WHERE wm.id = ?`,
        [id]
      );
      return sendSuccess(res, { message: 'Cập nhật đồng hồ thành công', data: rows[0] });
    }

    const idx = store.meters.findIndex((m) => m.id === id);
    if (idx === -1) throw new AppError('Không tìm thấy đồng hồ nước', 404, 'NOT_FOUND');
    const customerName = customer_id ? store.customers.find((c) => c.id === Number(customer_id))?.full_name : undefined;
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

/**
 * Replace a broken/expired water meter while preserving historical readings.
 */
router.post('/meters/:id/replace', authenticate, authorize('admin', 'staff'), async (req, res, next) => {
  try {
    const oldMeterId = Number(req.params.id);
    const {
      new_code,
      new_serial_number,
      old_meter_final_reading,
      new_meter_initial_reading = 0,
      replaced_at = new Date().toISOString().slice(0, 10),
      reason = 'Thay mới đồng hồ định kỳ / hỏng hóc',
    } = req.body || {};

    if (!new_code || !new_serial_number) {
      throw new AppError('Mã đồng hồ mới và số serial mới là bắt buộc', 400, 'VALIDATION_ERROR');
    }

    if (isDbReady()) {
      const result = await withTransaction(async (conn) => {
        const [oldRows] = await conn.query(`SELECT * FROM water_meters WHERE id = ?`, [oldMeterId]);
        if (!oldRows[0]) throw new AppError('Không tìm thấy đồng hồ cần thay', 404, 'NOT_FOUND');
        const oldMeter = oldRows[0];

        const [insertRes] = await conn.query(
          `INSERT INTO water_meters (meter_code, serial_number, customer_id, installed_at, initial_reading, last_reading, status, note)
           VALUES (?, ?, ?, ?, ?, ?, 'active', ?)`,
          [new_code.trim(), new_serial_number.trim(), oldMeter.customer_id, replaced_at, Number(new_meter_initial_reading), Number(new_meter_initial_reading), `Thay thế cho ${oldMeter.meter_code}`]
        );
        const newMeterId = insertRes.insertId;

        await conn.query(`UPDATE water_meters SET status = 'replaced', last_reading = ? WHERE id = ?`, [
          Number(old_meter_final_reading ?? oldMeter.last_reading),
          oldMeterId,
        ]);

        await conn.query(
          `INSERT INTO meter_replacements (customer_id, old_meter_id, new_meter_id, old_meter_final_reading, new_meter_initial_reading, replaced_at, reason, performed_by)
           VALUES (?, ?, ?, ?, ?, ?, ?, ?)`,
          [
            oldMeter.customer_id,
            oldMeterId,
            newMeterId,
            Number(old_meter_final_reading ?? oldMeter.last_reading),
            Number(new_meter_initial_reading),
            replaced_at,
            reason,
            req.user.id,
          ]
        );

        const [newRows] = await conn.query(
          `SELECT wm.*, wm.meter_code AS code, c.full_name AS customer_name
           FROM water_meters wm LEFT JOIN customers c ON c.id = wm.customer_id WHERE wm.id = ?`,
          [newMeterId]
        );
        return newRows[0];
      });
      return sendSuccess(res, { statusCode: 201, message: 'Thay thế đồng hồ thành công', data: result });
    }

    const oldMeter = store.meters.find((m) => m.id === oldMeterId);
    if (!oldMeter) throw new AppError('Không tìm thấy đồng hồ cần thay', 404, 'NOT_FOUND');

    oldMeter.status = 'replaced';
    if (old_meter_final_reading !== undefined) oldMeter.last_reading = Number(old_meter_final_reading);

    const newMeter = {
      id: Date.now(),
      code: new_code.trim(),
      serial_number: new_serial_number.trim(),
      customer_id: oldMeter.customer_id,
      customer_name: oldMeter.customer_name,
      installed_at: replaced_at,
      initial_reading: Number(new_meter_initial_reading),
      last_reading: Number(new_meter_initial_reading),
      status: 'active',
      note: `Thay thế cho ${oldMeter.code}`,
    };
    store.meters.unshift(newMeter);
    store.meterReplacements.unshift({
      id: Date.now() + 1,
      customer_id: oldMeter.customer_id,
      old_meter_id: oldMeterId,
      old_meter_code: oldMeter.code,
      new_meter_id: newMeter.id,
      new_meter_code: newMeter.code,
      old_meter_final_reading: Number(old_meter_final_reading ?? oldMeter.last_reading),
      new_meter_initial_reading: Number(new_meter_initial_reading),
      replaced_at,
      reason,
    });
    logActivity(req.user.fullName, `Thay đồng hồ ${oldMeter.code} bằng ${newMeter.code}`, 'meter', newMeter.id);
    return sendSuccess(res, { statusCode: 201, message: 'Thay thế đồng hồ thành công', data: newMeter });
  } catch (err) {
    return next(err);
  }
});

// =============================================================================
// METER READINGS (Supports normal, rollover, replacement, broken_estimate)
// =============================================================================
function computeConsumption({ previous_reading, current_reading, reading_type = 'normal', meter_max_scale }) {
  const prev = Number(previous_reading);
  const curr = Number(current_reading);
  if (Number.isNaN(prev) || Number.isNaN(curr) || prev < 0 || curr < 0) {
    throw new AppError('Chỉ số đồng hồ không được âm', 400, 'VALIDATION_ERROR');
  }

  if (reading_type === 'normal') {
    if (curr < prev) {
      throw new AppError(
        'Chỉ số cuối kỳ nhỏ hơn đầu kỳ. Nếu đồng hồ quay vòng/thay thế, vui lòng chọn đúng loại xử lý ngoại lệ.',
        400,
        'NEGATIVE_CONSUMPTION'
      );
    }
    return curr - prev;
  }

  if (reading_type === 'rollover') {
    const maxScale = Number(meter_max_scale);
    if (!maxScale || maxScale <= prev) {
      throw new AppError('Vui lòng nhập ngưỡng tối đa của đồng hồ (> chỉ số đầu kỳ) để tính quay vòng', 400, 'INVALID_ROLLOVER_SCALE');
    }
    return maxScale - prev + curr;
  }

  if (reading_type === 'replacement' || reading_type === 'broken_estimate') {
    // Replacement starts from new meter initial reading, or broken_estimate uses explicit consumption if >= 0
    return curr >= prev ? curr - prev : curr;
  }

  throw new AppError('Loại ghi chỉ số không hợp lệ', 400, 'VALIDATION_ERROR');
}

router.get('/readings', authenticate, async (req, res, next) => {
  try {
    if (isDbReady()) {
      const [rows] = await getPool().query(
        `SELECT mr.*, bp.period_code AS period, wm.meter_code, wm.customer_id,
                c.full_name AS customer_name, c.customer_type_id,
                u.full_name AS staff_name,
                CASE WHEN i.id IS NOT NULL THEN 1 ELSE 0 END AS invoiced
         FROM meter_readings mr
         INNER JOIN billing_periods bp ON bp.id = mr.billing_period_id
         INNER JOIN water_meters wm ON wm.id = mr.water_meter_id
         INNER JOIN customers c ON c.id = wm.customer_id
         LEFT JOIN users u ON u.id = mr.recorded_by
         LEFT JOIN invoices i ON i.meter_reading_id = mr.id AND i.status != 'cancelled'
         ORDER BY mr.id DESC`
      );
      return sendSuccess(res, {
        message: 'Lấy danh sách chỉ số thành công',
        data: rows.map((r) => ({ ...r, invoiced: Boolean(r.invoiced) })),
      });
    }
    return sendSuccess(res, { message: 'Lấy danh sách chỉ số thành công', data: store.readings });
  } catch (err) {
    return next(err);
  }
});

router.post('/readings', authenticate, authorize('admin', 'reader', 'staff'), async (req, res, next) => {
  try {
    const {
      period = '12/2026',
      meter_id,
      previous_reading,
      current_reading,
      reading_type = 'normal',
      meter_max_scale = null,
      reading_date = new Date().toISOString().slice(0, 10),
      staff_name,
      note = '',
    } = req.body || {};

    if (!meter_id) throw new AppError('Vui lòng chọn đồng hồ nước', 400, 'VALIDATION_ERROR');

    const consumption = computeConsumption({ previous_reading, current_reading, reading_type, meter_max_scale });

    if (isDbReady()) {
      const created = await withTransaction(async (conn) => {
        let [periodRows] = await conn.query(`SELECT id FROM billing_periods WHERE period_code = ? LIMIT 1`, [period]);
        let periodId = periodRows[0]?.id;
        if (!periodId) {
          const [pRes] = await conn.query(
            `INSERT INTO billing_periods (period_code, period_name, start_date, end_date, status)
             VALUES (?, ?, ?, ?, 'open')`,
            [period, `Kỳ ${period}`, `${reading_date.slice(0, 7)}-01`, reading_date]
          );
          periodId = pRes.insertId;
        }

        const [dup] = await conn.query(
          `SELECT id FROM meter_readings WHERE water_meter_id = ? AND billing_period_id = ? LIMIT 1`,
          [Number(meter_id), periodId]
        );
        if (dup.length > 0) {
          throw new AppError(`Đồng hồ đã được ghi chỉ số trong kỳ ${period}`, 409, 'DUPLICATE_READING');
        }

        const [meterRows] = await conn.query(
          `SELECT wm.*, c.full_name AS customer_name, c.customer_type_id
           FROM water_meters wm INNER JOIN customers c ON c.id = wm.customer_id
           WHERE wm.id = ?`,
          [Number(meter_id)]
        );
        if (!meterRows[0]) throw new AppError('Không tìm thấy đồng hồ nước', 404, 'METER_NOT_FOUND');

        const [ins] = await conn.query(
          `INSERT INTO meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note)
           VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
          [
            Number(meter_id),
            periodId,
            Number(previous_reading),
            Number(current_reading),
            consumption,
            reading_type,
            meter_max_scale ? Number(meter_max_scale) : null,
            reading_date,
            req.user.id,
            note,
          ]
        );
        await conn.query(`UPDATE water_meters SET last_reading = ? WHERE id = ?`, [Number(current_reading), Number(meter_id)]);

        return {
          id: ins.insertId,
          period,
          billing_period_id: periodId,
          meter_id: Number(meter_id),
          meter_code: meterRows[0].meter_code,
          customer_id: meterRows[0].customer_id,
          customer_name: meterRows[0].customer_name,
          customer_type_id: meterRows[0].customer_type_id,
          previous_reading: Number(previous_reading),
          current_reading: Number(current_reading),
          consumption,
          reading_type,
          meter_max_scale,
          reading_date,
          staff_name: staff_name || req.user.fullName,
          invoiced: false,
          note,
        };
      });
      return sendSuccess(res, { statusCode: 201, message: 'Ghi chỉ số thành công', data: created });
    }

    const dup = store.readings.find((r) => r.meter_id === Number(meter_id) && r.period === period);
    if (dup) {
      throw new AppError(`Đồng hồ đã được ghi chỉ số trong kỳ ${period}`, 409, 'DUPLICATE_READING');
    }
    const meter = store.meters.find((m) => m.id === Number(meter_id));
    if (!meter) throw new AppError('Không tìm thấy đồng hồ nước', 404, 'METER_NOT_FOUND');
    const customer = store.customers.find((c) => c.id === meter.customer_id);
    const bp = store.billingPeriods.find((b) => b.period_code === period);

    const created = {
      id: Date.now(),
      period,
      billing_period_id: bp ? bp.id : 2,
      meter_id: Number(meter_id),
      meter_code: meter.code,
      customer_id: meter.customer_id,
      customer_name: meter.customer_name,
      customer_type_id: customer?.customer_type_id || 1,
      previous_reading: Number(previous_reading),
      current_reading: Number(current_reading),
      consumption,
      reading_type,
      meter_max_scale: meter_max_scale ? Number(meter_max_scale) : null,
      reading_date,
      staff_name: staff_name || req.user.fullName,
      invoiced: false,
      note,
    };
    store.readings.unshift(created);
    meter.last_reading = Number(current_reading);
    logActivity(req.user.fullName, `Ghi chỉ số đồng hồ ${meter.code} (${consumption} m³)`, 'reading', created.id);
    return sendSuccess(res, { statusCode: 201, message: 'Ghi chỉ số thành công', data: created });
  } catch (err) {
    return next(err);
  }
});

router.put('/readings/:id', authenticate, authorize('admin', 'reader', 'staff'), async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    if (isDbReady()) {
      const [rows] = await getPool().query(
        `SELECT mr.*, (SELECT COUNT(*) FROM invoices i WHERE i.meter_reading_id = mr.id AND i.status != 'cancelled') AS inv_count
         FROM meter_readings mr WHERE mr.id = ?`,
        [id]
      );
      if (!rows[0]) throw new AppError('Không tìm thấy bản ghi chỉ số', 404, 'NOT_FOUND');
      if (rows[0].inv_count > 0) throw new AppError('Không thể sửa bản ghi chỉ số đã lập hóa đơn', 400, 'READING_INVOICED');

      const prev = Number(req.body.previous_reading ?? rows[0].previous_reading);
      const curr = Number(req.body.current_reading ?? rows[0].current_reading);
      const readingType = req.body.reading_type || rows[0].reading_type || 'normal';
      const maxScale = req.body.meter_max_scale ?? rows[0].meter_max_scale;
      const consumption = computeConsumption({ previous_reading: prev, current_reading: curr, reading_type: readingType, meter_max_scale: maxScale });

      await getPool().query(
        `UPDATE meter_readings SET previous_reading = ?, current_reading = ?, consumption = ?, reading_type = ?, meter_max_scale = ?, reading_date = COALESCE(?, reading_date), note = COALESCE(?, note) WHERE id = ?`,
        [prev, curr, consumption, readingType, maxScale, req.body.reading_date, req.body.note, id]
      );
      return sendSuccess(res, { message: 'Cập nhật chỉ số thành công', data: { ...rows[0], previous_reading: prev, current_reading: curr, consumption, reading_type: readingType } });
    }

    const idx = store.readings.findIndex((r) => r.id === id);
    if (idx === -1) throw new AppError('Không tìm thấy bản ghi chỉ số', 404, 'NOT_FOUND');
    if (store.readings[idx].invoiced) throw new AppError('Không thể sửa bản ghi chỉ số đã lập hóa đơn', 400, 'READING_INVOICED');

    const prev = Number(req.body.previous_reading ?? store.readings[idx].previous_reading);
    const curr = Number(req.body.current_reading ?? store.readings[idx].current_reading);
    const readingType = req.body.reading_type || store.readings[idx].reading_type || 'normal';
    const maxScale = req.body.meter_max_scale ?? store.readings[idx].meter_max_scale;
    const consumption = computeConsumption({ previous_reading: prev, current_reading: curr, reading_type: readingType, meter_max_scale: maxScale });

    store.readings[idx] = {
      ...store.readings[idx],
      ...req.body,
      previous_reading: prev,
      current_reading: curr,
      consumption,
      reading_type: readingType,
      meter_max_scale: maxScale,
    };
    return sendSuccess(res, { message: 'Cập nhật chỉ số thành công', data: store.readings[idx] });
  } catch (err) {
    return next(err);
  }
});

router.delete('/readings/:id', authenticate, authorize('admin', 'reader', 'staff'), async (req, res, next) => {
  try {
    const id = Number(req.params.id);
    if (isDbReady()) {
      const [rows] = await getPool().query(
        `SELECT mr.id, (SELECT COUNT(*) FROM invoices i WHERE i.meter_reading_id = mr.id AND i.status != 'cancelled') AS inv_count
         FROM meter_readings mr WHERE mr.id = ?`,
        [id]
      );
      if (!rows[0]) throw new AppError('Không tìm thấy bản ghi chỉ số', 404, 'NOT_FOUND');
      if (rows[0].inv_count > 0) throw new AppError('Không thể xóa bản ghi chỉ số đã lập hóa đơn', 400, 'READING_INVOICED');
      await getPool().query(`DELETE FROM meter_readings WHERE id = ?`, [id]);
      return sendSuccess(res, { message: 'Đã xóa bản ghi chỉ số', data: { id } });
    }

    const idx = store.readings.findIndex((r) => r.id === id);
    if (idx === -1) throw new AppError('Không tìm thấy bản ghi chỉ số', 404, 'NOT_FOUND');
    if (store.readings[idx].invoiced) throw new AppError('Không thể xóa bản ghi chỉ số đã lập hóa đơn', 400, 'READING_INVOICED');
    const [removed] = store.readings.splice(idx, 1);
    return sendSuccess(res, { message: 'Đã xóa bản ghi chỉ số', data: removed });
  } catch (err) {
    return next(err);
  }
});

module.exports = router;
