const defaultInvoiceModel = require('../models/invoiceModel');
const defaultTariffModel = require('../models/tariffModel');
const { calculateWaterBill } = require('./billingIntegrationService');
const {
  validateCreateInvoicePayload,
  validatePreviewInvoicePayload,
  validateUpdateInvoicePayload,
} = require('../validators/invoiceValidator');
const { AppError } = require('../utils/apiResponse');

function generateInvoiceCode(issueDate = new Date()) {
  const d = new Date(issueDate);
  const ym = `${d.getFullYear()}${String(d.getMonth() + 1).padStart(2, '0')}`;
  const rand = String(Math.floor(1000 + Math.random() * 9000));
  return `HD-${ym}-${rand}`;
}

/**
 * Factory creating the Invoice service with injectable repositories.
 */
function createInvoiceService(invoiceRepo = defaultInvoiceModel, tariffRepo = defaultTariffModel) {
  return {
    async listInvoices(query = {}) {
      const page = Math.max(1, Number(query.page || 1));
      const limit = Math.min(100, Math.max(1, Number(query.limit || 10)));
      const { items, total } = await invoiceRepo.findAll({
        status: query.status,
        billing_period_id: query.billing_period_id,
        customer_id: query.customer_id,
        search: query.search,
        page,
        limit,
      });
      return { items, meta: { page, limit, total } };
    },

    async getInvoiceById(id) {
      const invoice = await invoiceRepo.findById(id);
      if (!invoice) {
        throw new AppError('Không tìm thấy hóa đơn', 404, 'INVOICE_NOT_FOUND');
      }
      return invoice;
    },

    async getInvoicesByCustomer(customerId) {
      return invoiceRepo.findByCustomerId(customerId);
    },

    async previewInvoice(payload) {
      validatePreviewInvoicePayload(payload);

      let consumption;
      let customerTypeId;
      let reading = null;
      let targetDate = payload.target_date || null;

      if (payload.meter_reading_id !== undefined) {
        reading = await invoiceRepo.findReadingForBilling(payload.meter_reading_id);
        if (!reading) {
          throw new AppError('Không tìm thấy bản ghi chỉ số nước', 404, 'READING_NOT_FOUND');
        }
        consumption = Number(reading.consumption);
        customerTypeId = Number(reading.customer_type_id);
        targetDate = targetDate || reading.reading_date || null;
      } else {
        consumption = Number(payload.consumption);
        customerTypeId = Number(payload.customer_type_id);
      }

      const tariff = await tariffRepo.findActiveByCustomerType(customerTypeId, targetDate);
      if (!tariff) {
        throw new AppError('Chưa cấu hình biểu giá đang hiệu lực cho nhóm khách hàng này', 422, 'ACTIVE_TARIFF_NOT_FOUND');
      }

      const billing = calculateWaterBill(consumption, tariff);
      return {
        meter_reading_id: reading ? reading.id : null,
        customer_id: reading ? reading.customer_id : null,
        customer_type_id: customerTypeId,
        ...billing,
      };
    },

    async createInvoice(payload) {
      validateCreateInvoicePayload(payload);

      const reading = await invoiceRepo.findReadingForBilling(payload.meter_reading_id);
      if (!reading) {
        throw new AppError('Không tìm thấy bản ghi chỉ số nước', 404, 'READING_NOT_FOUND');
      }

      const existing = await invoiceRepo.findActiveInvoiceByReadingId(payload.meter_reading_id);
      if (existing) {
        throw new AppError(
          `Bản ghi chỉ số này đã được lập hóa đơn (${existing.invoice_code})`,
          409,
          'DUPLICATE_INVOICE'
        );
      }

      const tariff = await tariffRepo.findActiveByCustomerType(reading.customer_type_id, reading.reading_date);
      if (!tariff) {
        throw new AppError(
          'Chưa cấu hình biểu giá đang hiệu lực cho nhóm khách hàng này',
          422,
          'ACTIVE_TARIFF_NOT_FOUND'
        );
      }

      const consumption =
        reading.consumption !== undefined && reading.consumption !== null
          ? Number(reading.consumption)
          : Math.max(0, Number(reading.current_reading) - Number(reading.previous_reading));

      const billing = calculateWaterBill(consumption, tariff);
      const issueDate = new Date().toISOString().slice(0, 10);

      const invoiceData = {
        invoice_code: generateInvoiceCode(issueDate),
        customer_id: reading.customer_id,
        meter_reading_id: reading.id,
        billing_period_id: reading.billing_period_id,
        tariff_id: tariff.id,
        previous_reading: Number(reading.previous_reading),
        current_reading: Number(reading.current_reading),
        consumption: billing.consumption,
        water_amount: billing.water_amount,
        tax_amount: billing.tax_amount,
        env_fee_amount: billing.env_fee_amount,
        total_amount: billing.total_amount,
        issue_date: issueDate,
        due_date: payload.due_date || null,
        status: payload.status || 'unpaid',
        note: payload.note || null,
      };

      return invoiceRepo.create(invoiceData, billing.details);
    },

    async updateInvoice(id, payload) {
      const existing = await invoiceRepo.findById(id);
      if (!existing) {
        throw new AppError('Không tìm thấy hóa đơn', 404, 'INVOICE_NOT_FOUND');
      }

      validateUpdateInvoicePayload(payload);

      if (payload.status === 'cancelled' && Number(existing.paid_amount) > 0) {
        throw new AppError(
          'Không thể hủy hóa đơn đã phát sinh thanh toán',
          400,
          'CANNOT_CANCEL_PAID_INVOICE'
        );
      }

      return invoiceRepo.update(id, payload);
    },
  };
}

module.exports = {
  createInvoiceService,
  invoiceService: createInvoiceService(),
};
