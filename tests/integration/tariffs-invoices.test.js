const { describe, it, before, after } = require('node:test');
const assert = require('node:assert/strict');
const http = require('node:http');

const { createApp } = require('../../backend/src/app');
const { createTariffService } = require('../../backend/src/services/tariffService');
const { createInvoiceService } = require('../../backend/src/services/invoiceService');
const { createTariffController } = require('../../backend/src/controllers/tariffController');
const { createInvoiceController } = require('../../backend/src/controllers/invoiceController');
const { createTariffRoutes } = require('../../backend/src/routes/tariffRoutes');
const { createInvoiceRoutes } = require('../../backend/src/routes/invoiceRoutes');

function createInMemoryRepos() {
  let tariffSeq = 1;
  let invoiceSeq = 1;
  const tariffs = [];
  const invoices = [];
  const readings = [
    {
      id: 12,
      water_meter_id: 3,
      billing_period_id: 2,
      previous_reading: 1250,
      current_reading: 1275,
      consumption: 25,
      reading_date: '2026-12-01',
      customer_id: 5,
      customer_type_id: 1,
      customer_name: 'Nguyễn Văn A',
    },
    {
      id: 13,
      water_meter_id: 4,
      billing_period_id: 2,
      previous_reading: 500,
      current_reading: 500,
      consumption: 0,
      reading_date: '2026-12-01',
      customer_id: 6,
      customer_type_id: 1,
      customer_name: 'Trần Thị B',
    },
  ];

  const tariffRepo = {
    async findAll({ customer_type_id, status, page = 1, limit = 10 } = {}) {
      let filtered = [...tariffs];
      if (customer_type_id) filtered = filtered.filter((t) => t.customer_type_id === Number(customer_type_id));
      if (status) filtered = filtered.filter((t) => t.status === status);
      const start = (page - 1) * limit;
      return { items: filtered.slice(start, start + limit), total: filtered.length };
    },
    async findById(id) {
      return tariffs.find((t) => t.id === Number(id)) || null;
    },
    async findActiveByCustomerType(customerTypeId) {
      return tariffs.find((t) => t.customer_type_id === Number(customerTypeId) && t.status === 'active') || null;
    },
    async create(data) {
      if ((data.status || 'active') === 'active') {
        for (const t of tariffs) {
          if (t.customer_type_id === Number(data.customer_type_id) && t.status === 'active') {
            t.status = 'inactive';
          }
        }
      }
      const created = {
        id: tariffSeq++,
        ...data,
        tax_rate: Number(data.tax_rate ?? 0.05),
        env_fee_rate: Number(data.env_fee_rate ?? 0.1),
        status: data.status || 'active',
      };
      tariffs.push(created);
      return created;
    },
    async update(id, data) {
      const idx = tariffs.findIndex((t) => t.id === Number(id));
      tariffs[idx] = { ...tariffs[idx], ...data };
      return tariffs[idx];
    },
    async deactivate(id) {
      const idx = tariffs.findIndex((t) => t.id === Number(id));
      tariffs[idx].status = 'inactive';
      return tariffs[idx];
    },
  };

  const invoiceRepo = {
    async findAll({ status, customer_id, page = 1, limit = 10 } = {}) {
      let filtered = [...invoices];
      if (status) filtered = filtered.filter((i) => i.status === status);
      if (customer_id) filtered = filtered.filter((i) => i.customer_id === Number(customer_id));
      const start = (page - 1) * limit;
      return { items: filtered.slice(start, start + limit), total: filtered.length };
    },
    async findById(id) {
      return invoices.find((i) => i.id === Number(id)) || null;
    },
    async findByCustomerId(customerId) {
      return invoices.filter((i) => i.customer_id === Number(customerId));
    },
    async findReadingForBilling(readingId) {
      return readings.find((r) => r.id === Number(readingId)) || null;
    },
    async findActiveInvoiceByReadingId(readingId) {
      return invoices.find((i) => i.meter_reading_id === Number(readingId) && i.status !== 'cancelled') || null;
    },
    async create(invoiceData, details) {
      const created = {
        id: invoiceSeq++,
        ...invoiceData,
        paid_amount: 0,
        remaining_amount: invoiceData.total_amount,
        status: 'unpaid',
        details,
      };
      invoices.push(created);
      return created;
    },
    async update(id, data) {
      const idx = invoices.findIndex((i) => i.id === Number(id));
      invoices[idx] = { ...invoices[idx], ...data };
      return invoices[idx];
    },
  };

  return { tariffRepo, invoiceRepo };
}

describe('AquaBill Business APIs - Tariffs, Billing Integration & Invoices', () => {
  let server;
  let baseUrl;

  before(async () => {
    const { tariffRepo, invoiceRepo } = createInMemoryRepos();
    const tariffService = createTariffService(tariffRepo);
    const invoiceService = createInvoiceService(invoiceRepo, tariffRepo);

    const app = createApp({
      customTariffRoutes: createTariffRoutes(createTariffController(tariffService), { requireAuth: false }),
      customInvoiceRoutes: createInvoiceRoutes(createInvoiceController(invoiceService), { requireAuth: false }),
    });

    server = http.createServer(app);
    await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
    const { port } = server.address();
    baseUrl = `http://127.0.0.1:${port}/api`;
  });

  after(async () => {
    await new Promise((resolve) => server.close(resolve));
  });

  it('POST /api/tariffs rejects invalid non-contiguous tiers with 400', async () => {
    const res = await fetch(`${baseUrl}/tariffs`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        code: 'BG-ERR',
        name: 'Biểu giá lỗi',
        customer_type_id: 1,
        effective_from: '2026-01-01',
        tiers: [
          { tier_order: 1, min_usage: 0, max_usage: 10, unit_price: 5000 },
          { tier_order: 2, min_usage: 15, max_usage: 20, unit_price: 6000 },
        ],
      }),
    });
    assert.equal(res.status, 400);
    const body = await res.json();
    assert.equal(body.success, false);
    assert.equal(body.error.code, 'VALIDATION_ERROR');
  });

  it('POST /api/tariffs creates a valid tiered tariff and GET /api/tariffs returns it', async () => {
    const createRes = await fetch(`${baseUrl}/tariffs`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        code: 'BG-SH-2026',
        name: 'Biểu giá sinh hoạt 2026',
        customer_type_id: 1,
        tax_rate: 0.05,
        env_fee_rate: 0.1,
        effective_from: '2026-01-01',
        tiers: [
          { tier_order: 1, min_usage: 0, max_usage: 10, unit_price: 5000 },
          { tier_order: 2, min_usage: 10, max_usage: 20, unit_price: 6000 },
          { tier_order: 3, min_usage: 20, max_usage: 30, unit_price: 7000 },
          { tier_order: 4, min_usage: 30, max_usage: null, unit_price: 8000 },
        ],
      }),
    });
    assert.equal(createRes.status, 201);
    const created = await createRes.json();
    assert.equal(created.success, true);
    assert.equal(created.data.tiers.length, 4);

    const listRes = await fetch(`${baseUrl}/tariffs?customer_type_id=1`);
    assert.equal(listRes.status, 200);
    const listBody = await listRes.json();
    assert.equal(listBody.data.length, 1);
  });

  it('POST /api/invoices/preview computes exact tiered water bill for 25 m3', async () => {
    const res = await fetch(`${baseUrl}/invoices/preview`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ meter_reading_id: 12 }),
    });
    assert.equal(res.status, 200);
    const body = await res.json();
    assert.equal(body.data.consumption, 25);
    assert.equal(body.data.water_amount, 145000);
    assert.equal(body.data.tax_amount, 7250);
    assert.equal(body.data.env_fee_amount, 14500);
    assert.equal(body.data.total_amount, 166750);
    assert.equal(body.data.details.length, 3);
  });

  it('POST /api/invoices creates invoice and prevents duplicate invoice for same reading', async () => {
    const res1 = await fetch(`${baseUrl}/invoices`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        meter_reading_id: 12,
        due_date: '2026-12-20',
        note: 'Hóa đơn tháng 12',
      }),
    });
    assert.equal(res1.status, 201);
    const created = await res1.json();
    assert.equal(created.data.status, 'unpaid');
    assert.equal(created.data.total_amount, 166750);

    const resDup = await fetch(`${baseUrl}/invoices`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ meter_reading_id: 12 }),
    });
    assert.equal(resDup.status, 409);
    const dupBody = await resDup.json();
    assert.equal(dupBody.error.code, 'DUPLICATE_INVOICE');
  });

  it('POST /api/invoices handles zero consumption (0 m3) cleanly', async () => {
    const res = await fetch(`${baseUrl}/invoices`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ meter_reading_id: 13 }),
    });
    assert.equal(res.status, 201);
    const body = await res.json();
    assert.equal(body.data.consumption, 0);
    assert.equal(body.data.water_amount, 0);
    assert.equal(body.data.total_amount, 0);
    assert.equal(body.data.details.length, 0);
  });
});
