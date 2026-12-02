const { getPool, withTransaction, isDbReady } = require('../config/db');
const store = require('../config/memoryStore');

/**
 * Repository for invoices, invoice_details, and related meter reading lookups.
 */
const invoiceModel = {
  async findAll({ status, billing_period_id, customer_id, search, page = 1, limit = 10 } = {}) {
    if (!isDbReady()) {
      let filtered = [...store.invoices];
      if (status) filtered = filtered.filter((i) => i.status === status);
      if (billing_period_id) filtered = filtered.filter((i) => i.billing_period_id === Number(billing_period_id));
      if (customer_id) filtered = filtered.filter((i) => i.customer_id === Number(customer_id));
      if (search) {
        const q = search.trim().toLowerCase();
        filtered = filtered.filter(
          (i) => i.invoice_code.toLowerCase().includes(q) || (i.customer_name || '').toLowerCase().includes(q)
        );
      }
      const start = (Number(page) - 1) * Number(limit);
      return { items: filtered.slice(start, start + Number(limit)), total: filtered.length };
    }
    const pool = getPool();
    const conditions = [];
    const params = [];

    if (status) {
      conditions.push('i.status = ?');
      params.push(status);
    }
    if (billing_period_id) {
      conditions.push('i.billing_period_id = ?');
      params.push(Number(billing_period_id));
    }
    if (customer_id) {
      conditions.push('i.customer_id = ?');
      params.push(Number(customer_id));
    }
    if (search) {
      conditions.push('(i.invoice_code LIKE ? OR c.full_name LIKE ? OR c.customer_code LIKE ?)');
      const keyword = `%${search.trim()}%`;
      params.push(keyword, keyword, keyword);
    }

    const whereClause = conditions.length ? `WHERE ${conditions.join(' AND ')}` : '';
    const offset = (Number(page) - 1) * Number(limit);

    const [[{ total }]] = await pool.query(
      `SELECT COUNT(*) AS total
       FROM invoices i
       LEFT JOIN customers c ON c.id = i.customer_id
       ${whereClause}`,
      params
    );

    const [items] = await pool.query(
      `SELECT i.*,
              (i.total_amount - i.paid_amount) AS remaining_amount,
              c.customer_code, c.full_name AS customer_name, c.phone AS customer_phone,
              bp.period_code AS period
       FROM invoices i
       LEFT JOIN customers c ON c.id = i.customer_id
       LEFT JOIN billing_periods bp ON bp.id = i.billing_period_id
       ${whereClause}
       ORDER BY i.id DESC
       LIMIT ? OFFSET ?`,
      [...params, Number(limit), offset]
    );

    return { items, total };
  },

  async findById(id) {
    if (!isDbReady()) {
      return store.invoices.find((i) => i.id === Number(id)) || null;
    }
    const pool = getPool();
    const [rows] = await pool.query(
      `SELECT i.*,
              (i.total_amount - i.paid_amount) AS remaining_amount,
              c.customer_code, c.full_name AS customer_name, c.address AS customer_address, c.phone AS customer_phone,
              bp.period_code AS period
       FROM invoices i
       LEFT JOIN customers c ON c.id = i.customer_id
       LEFT JOIN billing_periods bp ON bp.id = i.billing_period_id
       WHERE i.id = ?`,
      [Number(id)]
    );
    if (rows.length === 0) return null;

    const [details] = await pool.query(
      `SELECT * FROM invoice_details WHERE invoice_id = ? ORDER BY tier_order ASC`,
      [Number(id)]
    );
    return { ...rows[0], details };
  },

  async findByCustomerId(customerId) {
    if (!isDbReady()) {
      return store.invoices.filter((i) => i.customer_id === Number(customerId));
    }
    const pool = getPool();
    const [rows] = await pool.query(
      `SELECT i.*, (i.total_amount - i.paid_amount) AS remaining_amount,
              bp.period_code AS period
       FROM invoices i
       LEFT JOIN billing_periods bp ON bp.id = i.billing_period_id
       WHERE i.customer_id = ?
       ORDER BY i.id DESC`,
      [Number(customerId)]
    );
    return rows;
  },

  async findReadingForBilling(meterReadingId) {
    if (!isDbReady()) {
      return store.readings.find((r) => r.id === Number(meterReadingId)) || null;
    }
    const pool = getPool();
    const [rows] = await pool.query(
      `SELECT mr.id, mr.water_meter_id, mr.billing_period_id,
              mr.previous_reading, mr.current_reading, mr.consumption, mr.reading_date,
              wm.customer_id, c.customer_type_id, c.full_name AS customer_name
       FROM meter_readings mr
       INNER JOIN water_meters wm ON wm.id = mr.water_meter_id
       INNER JOIN customers c ON c.id = wm.customer_id
       WHERE mr.id = ?`,
      [Number(meterReadingId)]
    );
    return rows[0] || null;
  },

  async findActiveInvoiceByReadingId(meterReadingId) {
    if (!isDbReady()) {
      return store.invoices.find((i) => i.meter_reading_id === Number(meterReadingId) && i.status !== 'cancelled') || null;
    }
    const pool = getPool();
    const [rows] = await pool.query(
      `SELECT id, invoice_code, status FROM invoices
       WHERE meter_reading_id = ? AND status != 'cancelled'
       LIMIT 1`,
      [Number(meterReadingId)]
    );
    return rows[0] || null;
  },

  async create(invoiceData, details) {
    if (!isDbReady()) {
      const reading = store.readings.find((r) => r.id === Number(invoiceData.meter_reading_id));
      const customer = store.customers.find((c) => c.id === Number(invoiceData.customer_id));
      const created = {
        id: Date.now(),
        ...invoiceData,
        customer_name: reading?.customer_name || customer?.full_name || '',
        customer_type_id: customer?.customer_type_id || 1,
        customer_type_name: customer?.customer_type_name || '',
        period: reading?.period || '12/2026',
        paid_amount: 0,
        remaining_amount: invoiceData.total_amount,
        status: invoiceData.status || 'unpaid',
        details,
      };
      if (reading) reading.invoiced = true;
      store.invoices.unshift(created);
      return created;
    }
    return withTransaction(async (conn) => {
      const [result] = await conn.query(
        `INSERT INTO invoices (
          invoice_code, customer_id, meter_reading_id, billing_period_id, tariff_id,
          previous_reading, current_reading, consumption,
          water_amount, tax_amount, env_fee_amount, total_amount, paid_amount,
          issue_date, due_date, status, note
        ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)`,
        [
          invoiceData.invoice_code,
          invoiceData.customer_id,
          invoiceData.meter_reading_id,
          invoiceData.billing_period_id,
          invoiceData.tariff_id,
          invoiceData.previous_reading,
          invoiceData.current_reading,
          invoiceData.consumption,
          invoiceData.water_amount,
          invoiceData.tax_amount,
          invoiceData.env_fee_amount,
          invoiceData.total_amount,
          0,
          invoiceData.issue_date,
          invoiceData.due_date || null,
          invoiceData.status || 'unpaid',
          invoiceData.note || null,
        ]
      );

      const invoiceId = result.insertId;
      for (const item of details) {
        await conn.query(
          `INSERT INTO invoice_details (invoice_id, tier_order, range_label, quantity, unit_price, amount)
           VALUES (?, ?, ?, ?, ?, ?)`,
          [invoiceId, item.tier_order, item.range_label, item.quantity, item.unit_price, item.amount]
        );
      }

      const [createdRows] = await conn.query(
        `SELECT i.*, (i.total_amount - i.paid_amount) AS remaining_amount,
                c.customer_code, c.full_name AS customer_name, c.phone AS customer_phone,
                bp.period_code AS period
         FROM invoices i
         LEFT JOIN customers c ON c.id = i.customer_id
         LEFT JOIN billing_periods bp ON bp.id = i.billing_period_id
         WHERE i.id = ?`,
        [invoiceId]
      );
      const [createdDetails] = await conn.query(
        `SELECT * FROM invoice_details WHERE invoice_id = ? ORDER BY tier_order ASC`,
        [invoiceId]
      );
      return { ...createdRows[0], details: createdDetails };
    });
  },

  async update(id, data) {
    if (!isDbReady()) {
      const idx = store.invoices.findIndex((i) => i.id === Number(id));
      if (idx === -1) return null;
      store.invoices[idx] = { ...store.invoices[idx], ...data };
      const readingId = store.invoices[idx].meter_reading_id;
      const reading = store.readings.find((r) => r.id === Number(readingId));
      if (reading) {
        reading.invoiced = store.invoices.some(
          (i) => i.meter_reading_id === Number(readingId) && i.status !== 'cancelled'
        );
      }
      return store.invoices[idx];
    }
    const pool = getPool();
    const fields = [];
    const params = [];
    for (const key of ['due_date', 'status', 'note']) {
      if (data[key] !== undefined) {
        fields.push(`${key} = ?`);
        params.push(data[key]);
      }
    }
    if (fields.length > 0) {
      await pool.query(`UPDATE invoices SET ${fields.join(', ')} WHERE id = ?`, [...params, Number(id)]);
    }
    return this.findById(id);
  },
};

module.exports = invoiceModel;
