const { describe, it, before, after } = require('node:test');
const assert = require('node:assert/strict');
const http = require('node:http');

const { createApp } = require('../../backend/src/app');

describe('AquaBill Full System Integration – Auth, RBAC, Meters, Readings, Billing, Payments, Reports & Settings', () => {
  let server;
  let baseUrl;
  let adminToken;
  let accountantToken;
  let readerToken;
  let staffToken;

  before(async () => {
    const app = createApp();
    server = http.createServer(app);
    await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
    baseUrl = `http://127.0.0.1:${server.address().port}/api`;
  });

  after(async () => {
    await new Promise((resolve) => server.close(resolve));
  });

  async function api(path, { method = 'GET', token = null, body = undefined } = {}) {
    const res = await fetch(`${baseUrl}${path}`, {
      method,
      headers: {
        'Content-Type': 'application/json',
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
      ...(body !== undefined ? { body: JSON.stringify(body) } : {}),
    });
    const json = await res.json();
    return { status: res.status, json };
  }

  it('Authentication: rejects missing token (401), wrong password (401), and issues real JWT on valid login', async () => {
    const unauth = await api('/customers');
    assert.equal(unauth.status, 401);

    const badPass = await api('/auth/login', {
      method: 'POST',
      body: { username: 'kieugiahuy', password: 'wrongpassword' },
    });
    assert.equal(badPass.status, 401);

    const adminLogin = await api('/auth/login', {
      method: 'POST',
      body: { username: 'ngogiahuy', password: '123456' },
    });
    assert.equal(adminLogin.status, 200);
    adminToken = adminLogin.json.data.token;
    assert.ok(adminToken.split('.').length === 3);

    const accLogin = await api('/auth/login', {
      method: 'POST',
      body: { username: 'kieugiahuy', password: '123456' },
    });
    accountantToken = accLogin.json.data.token;

    const readerLogin = await api('/auth/login', {
      method: 'POST',
      body: { username: 'dinhtiendat', password: '123456' },
    });
    readerToken = readerLogin.json.data.token;

    const staffLogin = await api('/auth/login', {
      method: 'POST',
      body: { username: 'nguyentrungduc', password: '123456' },
    });
    staffToken = staffLogin.json.data.token;

    const me = await api('/auth/me', { token: accountantToken });
    assert.equal(me.status, 200);
    assert.equal(me.json.data.role, 'accountant');
  });

  it('RBAC Authorization: blocks unauthorized roles with 403 Forbidden', async () => {
    const readerCreateInvoice = await api('/invoices', {
      method: 'POST',
      token: readerToken,
      body: { meter_reading_id: 15 },
    });
    assert.equal(readerCreateInvoice.status, 403);

    const accUpdateSettings = await api('/settings', {
      method: 'PUT',
      token: accountantToken,
      body: { dueDays: 20 },
    });
    assert.equal(accUpdateSettings.status, 403);
  });

  it('Customers & Water Meters: creates customer, meter, replaces meter preserving history', async () => {
    const cRes = await api('/customers', {
      method: 'POST',
      token: staffToken,
      body: {
        code: 'KH-TEST-01',
        full_name: 'Khách hàng Kiểm thử',
        phone: '0911223344',
        address: 'Hà Nội',
        customer_type_id: 1,
      },
    });
    assert.equal(cRes.status, 201);
    const customerId = cRes.json.data.id;

    const dupCust = await api('/customers', {
      method: 'POST',
      token: staffToken,
      body: {
        code: 'KH-TEST-01',
        full_name: 'Trùng mã',
        phone: '0911223344',
        address: 'Hà Nội',
      },
    });
    assert.equal(dupCust.status, 409);

    const mRes = await api('/meters', {
      method: 'POST',
      token: staffToken,
      body: {
        code: 'DH-TEST-01',
        serial_number: 'SN-TEST-01',
        customer_id: customerId,
        installed_at: '2026-12-01',
        initial_reading: 9980,
      },
    });
    assert.equal(mRes.status, 201);
    const oldMeterId = mRes.json.data.id;

    // Test rollover reading: (10000 - 9980) + 15 = 35 m3
    const rolloverRes = await api('/readings', {
      method: 'POST',
      token: readerToken,
      body: {
        period: '12/2026',
        meter_id: oldMeterId,
        previous_reading: 9980,
        current_reading: 15,
        reading_type: 'rollover',
        meter_max_scale: 10000,
        reading_date: '2026-12-02',
      },
    });
    assert.equal(rolloverRes.status, 201);
    assert.equal(rolloverRes.json.data.consumption, 35);

    // Replace meter
    const repRes = await api(`/meters/${oldMeterId}/replace`, {
      method: 'POST',
      token: staffToken,
      body: {
        new_code: 'DH-TEST-02',
        new_serial_number: 'SN-TEST-02',
        old_meter_final_reading: 15,
        new_meter_initial_reading: 0,
        reason: 'Kiểm định thay mới',
      },
    });
    assert.equal(repRes.status, 201);

    const oldDetail = await api(`/meters/${oldMeterId}`, { token: staffToken });
    assert.equal(oldDetail.json.data.status, 'replaced');
    assert.equal(oldDetail.json.data.replacements.length, 1);
  });

  it('Meter Readings: rejects negative consumption and duplicate reading in same period', async () => {
    const negRes = await api('/readings', {
      method: 'POST',
      token: readerToken,
      body: {
        period: '12/2026',
        meter_id: 6,
        previous_reading: 500,
        current_reading: 450,
        reading_type: 'normal',
      },
    });
    assert.equal(negRes.status, 400);
    assert.equal(negRes.json.error.code, 'NEGATIVE_CONSUMPTION');

    const dupRes = await api('/readings', {
      method: 'POST',
      token: readerToken,
      body: {
        period: '12/2026',
        meter_id: 1,
        previous_reading: 1275,
        current_reading: 1280,
      },
    });
    assert.equal(dupRes.status, 409);
  });

  it('Invoices & Payments: draft -> issued -> partial payment -> overpayment guard -> full payment -> duplicate guard', async () => {
    const invRes = await api('/invoices', {
      method: 'POST',
      token: accountantToken,
      body: { meter_reading_id: 15, due_date: '2026-12-20', status: 'draft' },
    });
    assert.equal(invRes.status, 201);
    const invId = invRes.json.data.id;
    const total = invRes.json.data.total_amount;
    assert.equal(invRes.json.data.status, 'draft');

    // Cannot pay draft invoice
    const payDraft = await api('/payments', {
      method: 'POST',
      token: accountantToken,
      body: { invoice_id: invId, amount: 10000, method: 'cash' },
    });
    assert.equal(payDraft.status, 400);

    // Issue draft invoice
    const issueRes = await api(`/invoices/${invId}`, {
      method: 'PUT',
      token: accountantToken,
      body: { status: 'issued' },
    });
    assert.equal(issueRes.status, 200);
    assert.equal(issueRes.json.data.status, 'issued');

    // Partial payment
    const partialRes = await api('/payments', {
      method: 'POST',
      token: accountantToken,
      body: { invoice_id: invId, amount: 50000, method: 'cash' },
    });
    assert.equal(partialRes.status, 201);
    assert.equal(partialRes.json.data.invoice.status, 'partial');

    // Overpayment rejected
    const overRes = await api('/payments', {
      method: 'POST',
      token: accountantToken,
      body: { invoice_id: invId, amount: total, method: 'cash' },
    });
    assert.equal(overRes.status, 400);
    assert.equal(overRes.json.error.code, 'OVERPAYMENT');

    // Remaining payment -> paid
    const rem = total - 50000;
    const fullRes = await api('/payments', {
      method: 'POST',
      token: accountantToken,
      body: { invoice_id: invId, amount: rem, method: 'bank_transfer' },
    });
    assert.equal(fullRes.status, 201);
    assert.equal(fullRes.json.data.invoice.status, 'paid');

    // Duplicate payment after paid rejected
    const dupPay = await api('/payments', {
      method: 'POST',
      token: accountantToken,
      body: { invoice_id: invId, amount: 1000, method: 'cash' },
    });
    assert.equal(dupPay.status, 409);

    // Cancel an unpaid invoice unlocks its reading for re-issuance
    const inv2Res = await api('/invoices', {
      method: 'POST',
      token: accountantToken,
      body: { meter_reading_id: 17, due_date: '2026-12-20', status: 'draft' },
    });
    assert.equal(inv2Res.status, 201);
    const inv2Id = inv2Res.json.data.id;

    const cancelRes = await api(`/invoices/${inv2Id}`, {
      method: 'PUT',
      token: accountantToken,
      body: { status: 'cancelled' },
    });
    assert.equal(cancelRes.status, 200);
    assert.equal(cancelRes.json.data.status, 'cancelled');

    const readingsAfterCancel = await api('/readings', { token: accountantToken });
    const reading17 = readingsAfterCancel.json.data.find((r) => r.id === 17);
    assert.equal(reading17.invoiced, false);

    const reissueRes = await api('/invoices', {
      method: 'POST',
      token: accountantToken,
      body: { meter_reading_id: 17, due_date: '2026-12-22', status: 'issued' },
    });
    assert.equal(reissueRes.status, 201);
  });

  it('Reports & Settings: returns live dashboard/analytics and admin updates settings', async () => {
    const dash = await api('/reports/dashboard', { token: accountantToken });
    assert.equal(dash.status, 200);
    assert.ok(dash.json.data.totalCustomers >= 9);

    const analytics = await api('/reports/analytics', { token: accountantToken });
    assert.equal(analytics.status, 200);
    assert.ok(analytics.json.data.debtAging !== undefined);

    const putSettings = await api('/settings', {
      method: 'PUT',
      token: adminToken,
      body: { dueDays: 20 },
    });
    assert.equal(putSettings.status, 200);
    assert.equal(putSettings.json.data.dueDays, 20);
  });
});
