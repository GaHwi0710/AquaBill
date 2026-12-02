const { AppError } = require('../utils/apiResponse');

const ALLOWED_INVOICE_STATUSES = ['draft', 'issued', 'unpaid', 'partial', 'paid', 'overdue', 'cancelled'];

/**
 * Validate payload for creating an invoice from a meter reading.
 */
function validateCreateInvoicePayload(payload) {
  const errors = [];
  const readingId = Number(payload.meter_reading_id);

  if (!Number.isInteger(readingId) || readingId <= 0) {
    errors.push({ field: 'meter_reading_id', message: 'Mã bản ghi chỉ số (meter_reading_id) không hợp lệ' });
  }

  if (payload.due_date !== undefined && payload.due_date !== null) {
    if (Number.isNaN(Date.parse(payload.due_date))) {
      errors.push({ field: 'due_date', message: 'Hạn thanh toán không đúng định dạng ngày' });
    }
  }

  if (payload.status !== undefined && !['draft', 'issued', 'unpaid'].includes(payload.status)) {
    errors.push({ field: 'status', message: 'Trạng thái khởi tạo chỉ hỗ trợ draft, issued hoặc unpaid' });
  }

  if (errors.length > 0) {
    throw new AppError('Dữ liệu lập hóa đơn không hợp lệ', 400, 'VALIDATION_ERROR', errors);
  }
}

/**
 * Validate payload for previewing water billing calculation.
 */
function validatePreviewInvoicePayload(payload) {
  const errors = [];
  const hasReadingId = payload.meter_reading_id !== undefined;
  const hasDirectInput = payload.consumption !== undefined && payload.customer_type_id !== undefined;

  if (!hasReadingId && !hasDirectInput) {
    errors.push({
      field: 'meter_reading_id',
      message: 'Cần cung cấp meter_reading_id hoặc cặp (consumption, customer_type_id)',
    });
  }

  if (hasDirectInput) {
    const consumption = Number(payload.consumption);
    const customerTypeId = Number(payload.customer_type_id);
    if (Number.isNaN(consumption) || consumption < 0) {
      errors.push({ field: 'consumption', message: 'Lượng nước tiêu thụ phải >= 0' });
    }
    if (!Number.isInteger(customerTypeId) || customerTypeId <= 0) {
      errors.push({ field: 'customer_type_id', message: 'Nhóm khách hàng không hợp lệ' });
    }
  }

  if (errors.length > 0) {
    throw new AppError('Dữ liệu tính thử không hợp lệ', 400, 'VALIDATION_ERROR', errors);
  }
}

/**
 * Validate payload for updating invoice metadata/status under business rules.
 */
function validateUpdateInvoicePayload(payload) {
  const errors = [];

  if (payload.due_date !== undefined && Number.isNaN(Date.parse(payload.due_date))) {
    errors.push({ field: 'due_date', message: 'Hạn thanh toán không hợp lệ' });
  }

  if (payload.status !== undefined && !ALLOWED_INVOICE_STATUSES.includes(payload.status)) {
    errors.push({ field: 'status', message: 'Trạng thái hóa đơn không hợp lệ' });
  }

  if (errors.length > 0) {
    throw new AppError('Dữ liệu cập nhật hóa đơn không hợp lệ', 400, 'VALIDATION_ERROR', errors);
  }
}

module.exports = {
  ALLOWED_INVOICE_STATUSES,
  validateCreateInvoicePayload,
  validatePreviewInvoicePayload,
  validateUpdateInvoicePayload,
};
