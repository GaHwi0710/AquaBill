const { getPool, withTransaction, isDbReady } = require('../config/db');
const store = require('../config/memoryStore');

function isDateWithinTariff(tariff, targetDate) {
  const from = tariff.effective_from ? String(tariff.effective_from).slice(0, 10) : '0000-01-01';
  const to = tariff.effective_to ? String(tariff.effective_to).slice(0, 10) : null;
  return from <= targetDate && (!to || to >= targetDate);
}

/**
 * Repository for water_tariffs and tariff_tiers (MySQL with memoryStore parity).
 */
const tariffModel = {
  async findAll({ customer_type_id, status, page = 1, limit = 10 } = {}) {
    if (!isDbReady()) {
      let filtered = [...store.tariffs];
      if (customer_type_id) filtered = filtered.filter((t) => t.customer_type_id === Number(customer_type_id));
      if (status) filtered = filtered.filter((t) => t.status === status);
      const start = (Number(page) - 1) * Number(limit);
      return { items: filtered.slice(start, start + Number(limit)), total: filtered.length };
    }
    const pool = getPool();
    const conditions = [];
    const params = [];

    if (customer_type_id) {
      conditions.push('wt.customer_type_id = ?');
      params.push(Number(customer_type_id));
    }
    if (status) {
      conditions.push('wt.status = ?');
      params.push(status);
    }

    const whereClause = conditions.length ? `WHERE ${conditions.join(' AND ')}` : '';
    const offset = (Number(page) - 1) * Number(limit);

    const [[{ total }]] = await pool.query(
      `SELECT COUNT(*) AS total FROM water_tariffs wt ${whereClause}`,
      params
    );

    const [tariffs] = await pool.query(
      `SELECT wt.*, ct.name AS customer_type_name
       FROM water_tariffs wt
       LEFT JOIN customer_types ct ON ct.id = wt.customer_type_id
       ${whereClause}
       ORDER BY wt.id DESC
       LIMIT ? OFFSET ?`,
      [...params, Number(limit), offset]
    );

    if (tariffs.length === 0) return { items: [], total };

    const tariffIds = tariffs.map((t) => t.id);
    const [tiers] = await pool.query(
      `SELECT * FROM tariff_tiers WHERE tariff_id IN (?) ORDER BY tier_order ASC`,
      [tariffIds]
    );

    const tiersByTariff = new Map();
    for (const tier of tiers) {
      if (!tiersByTariff.has(tier.tariff_id)) tiersByTariff.set(tier.tariff_id, []);
      tiersByTariff.get(tier.tariff_id).push(tier);
    }

    const items = tariffs.map((t) => ({ ...t, tiers: tiersByTariff.get(t.id) || [] }));
    return { items, total };
  },

  async findById(id) {
    if (!isDbReady()) {
      return store.tariffs.find((t) => t.id === Number(id)) || null;
    }
    const pool = getPool();
    const [rows] = await pool.query(
      `SELECT wt.*, ct.name AS customer_type_name
       FROM water_tariffs wt
       LEFT JOIN customer_types ct ON ct.id = wt.customer_type_id
       WHERE wt.id = ?`,
      [Number(id)]
    );
    if (rows.length === 0) return null;

    const [tiers] = await pool.query(
      `SELECT * FROM tariff_tiers WHERE tariff_id = ? ORDER BY tier_order ASC`,
      [Number(id)]
    );
    return { ...rows[0], tiers };
  },

  async findActiveByCustomerType(customerTypeId, targetDate = null) {
    const dateParam = (targetDate ? String(targetDate).slice(0, 10) : null) || new Date().toISOString().slice(0, 10);
    if (!isDbReady()) {
      const candidates = store.tariffs
        .filter((t) => t.customer_type_id === Number(customerTypeId) && t.status === 'active' && isDateWithinTariff(t, dateParam))
        .sort((a, b) => String(b.effective_from).localeCompare(String(a.effective_from)) || b.id - a.id);
      return candidates[0] || null;
    }
    const pool = getPool();
    const [rows] = await pool.query(
      `SELECT * FROM water_tariffs
       WHERE customer_type_id = ?
         AND status = 'active'
         AND effective_from <= ?
         AND (effective_to IS NULL OR effective_to >= ?)
       ORDER BY effective_from DESC, id DESC
       LIMIT 1`,
      [Number(customerTypeId), dateParam, dateParam]
    );
    if (rows.length === 0) return null;

    const [tiers] = await pool.query(
      `SELECT * FROM tariff_tiers WHERE tariff_id = ? ORDER BY tier_order ASC`,
      [rows[0].id]
    );
    return { ...rows[0], tiers };
  },

  async create(data) {
    if (!isDbReady()) {
      if ((data.status || 'active') === 'active') {
        for (const t of store.tariffs) {
          if (t.customer_type_id === Number(data.customer_type_id) && t.status === 'active') {
            t.status = 'inactive';
          }
        }
      }
      const typeName = store.customerTypes.find((c) => c.id === Number(data.customer_type_id))?.name || '';
      const created = {
        id: Date.now(),
        code: data.code.trim(),
        name: data.name.trim(),
        customer_type_id: Number(data.customer_type_id),
        customer_type_name: typeName,
        tax_rate: Number(data.tax_rate ?? 0.05),
        env_fee_rate: Number(data.env_fee_rate ?? 0.1),
        effective_from: data.effective_from,
        effective_to: data.effective_to || null,
        status: data.status || 'active',
        tiers: data.tiers,
      };
      store.tariffs.unshift(created);
      return created;
    }
    return withTransaction(async (conn) => {
      if ((data.status || 'active') === 'active') {
        await conn.query(
          `UPDATE water_tariffs SET status = 'inactive' WHERE customer_type_id = ? AND status = 'active'`,
          [Number(data.customer_type_id)]
        );
      }

      const [result] = await conn.query(
        `INSERT INTO water_tariffs (code, name, customer_type_id, tax_rate, env_fee_rate, effective_from, effective_to, status)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?)`,
        [
          data.code.trim(),
          data.name.trim(),
          Number(data.customer_type_id),
          Number(data.tax_rate ?? 0.05),
          Number(data.env_fee_rate ?? 0.1),
          data.effective_from,
          data.effective_to || null,
          data.status || 'active',
        ]
      );

      const tariffId = result.insertId;
      for (const tier of data.tiers) {
        await conn.query(
          `INSERT INTO tariff_tiers (tariff_id, tier_order, min_usage, max_usage, unit_price)
           VALUES (?, ?, ?, ?, ?)`,
          [
            tariffId,
            Number(tier.tier_order),
            Number(tier.min_usage),
            tier.max_usage === null || tier.max_usage === undefined ? null : Number(tier.max_usage),
            Number(tier.unit_price),
          ]
        );
      }

      const [createdRows] = await conn.query(`SELECT * FROM water_tariffs WHERE id = ?`, [tariffId]);
      const [createdTiers] = await conn.query(
        `SELECT * FROM tariff_tiers WHERE tariff_id = ? ORDER BY tier_order ASC`,
        [tariffId]
      );
      return { ...createdRows[0], tiers: createdTiers };
    });
  },

  async update(id, data) {
    if (!isDbReady()) {
      const idx = store.tariffs.findIndex((t) => t.id === Number(id));
      if (idx === -1) return null;
      const nextTypeId = data.customer_type_id ? Number(data.customer_type_id) : store.tariffs[idx].customer_type_id;
      const typeName = store.customerTypes.find((c) => c.id === nextTypeId)?.name || store.tariffs[idx].customer_type_name;
      store.tariffs[idx] = {
        ...store.tariffs[idx],
        ...data,
        customer_type_id: nextTypeId,
        customer_type_name: typeName,
      };
      return store.tariffs[idx];
    }
    return withTransaction(async (conn) => {
      const fields = [];
      const params = [];
      const updatable = ['code', 'name', 'customer_type_id', 'tax_rate', 'env_fee_rate', 'effective_from', 'effective_to', 'status'];

      for (const key of updatable) {
        if (data[key] !== undefined) {
          fields.push(`${key} = ?`);
          params.push(data[key]);
        }
      }

      if (fields.length > 0) {
        await conn.query(`UPDATE water_tariffs SET ${fields.join(', ')} WHERE id = ?`, [...params, Number(id)]);
      }

      if (Array.isArray(data.tiers)) {
        await conn.query(`DELETE FROM tariff_tiers WHERE tariff_id = ?`, [Number(id)]);
        for (const tier of data.tiers) {
          await conn.query(
            `INSERT INTO tariff_tiers (tariff_id, tier_order, min_usage, max_usage, unit_price)
             VALUES (?, ?, ?, ?, ?)`,
            [
              Number(id),
              Number(tier.tier_order),
              Number(tier.min_usage),
              tier.max_usage === null || tier.max_usage === undefined ? null : Number(tier.max_usage),
              Number(tier.unit_price),
            ]
          );
        }
      }

      const [updatedRows] = await conn.query(`SELECT * FROM water_tariffs WHERE id = ?`, [Number(id)]);
      const [updatedTiers] = await conn.query(
        `SELECT * FROM tariff_tiers WHERE tariff_id = ? ORDER BY tier_order ASC`,
        [Number(id)]
      );
      return { ...updatedRows[0], tiers: updatedTiers };
    });
  },

  async deactivate(id) {
    if (!isDbReady()) {
      const idx = store.tariffs.findIndex((t) => t.id === Number(id));
      if (idx !== -1) store.tariffs[idx].status = 'inactive';
      return store.tariffs[idx] || null;
    }
    const pool = getPool();
    await pool.query(`UPDATE water_tariffs SET status = 'inactive' WHERE id = ?`, [Number(id)]);
    return this.findById(id);
  },
};

module.exports = tariffModel;
