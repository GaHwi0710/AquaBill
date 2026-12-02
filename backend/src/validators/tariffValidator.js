const { AppError } = require('../utils/apiResponse');

/**
 * Validate water tariff payload and tier continuity/non-overlap rules.
 */
function validateTariffPayload(payload, { isUpdate = false } = {}) {
  const errors = [];

  if (!isUpdate || payload.code !== undefined) {
    if (!payload.code || typeof payload.code !== 'string' || !payload.code.trim()) {
      errors.push({ field: 'code', message: 'Mã biểu giá không được để trống' });
    }
  }

  if (!isUpdate || payload.name !== undefined) {
    if (!payload.name || typeof payload.name !== 'string' || !payload.name.trim()) {
      errors.push({ field: 'name', message: 'Tên biểu giá không được để trống' });
    }
  }

  if (!isUpdate || payload.customer_type_id !== undefined) {
    const typeId = Number(payload.customer_type_id);
    if (!Number.isInteger(typeId) || typeId <= 0) {
      errors.push({ field: 'customer_type_id', message: 'Nhóm khách hàng không hợp lệ' });
    }
  }

  if (payload.tax_rate !== undefined) {
    const tax = Number(payload.tax_rate);
    if (Number.isNaN(tax) || tax < 0 || tax > 1) {
      errors.push({ field: 'tax_rate', message: 'Thuế suất phải nằm trong khoảng 0 đến 1' });
    }
  }

  if (payload.env_fee_rate !== undefined) {
    const fee = Number(payload.env_fee_rate);
    if (Number.isNaN(fee) || fee < 0 || fee > 1) {
      errors.push({ field: 'env_fee_rate', message: 'Phí bảo vệ môi trường phải nằm trong khoảng 0 đến 1' });
    }
  }

  if (!isUpdate || payload.effective_from !== undefined) {
    if (!payload.effective_from || Number.isNaN(Date.parse(payload.effective_from))) {
      errors.push({ field: 'effective_from', message: 'Ngày bắt đầu áp dụng không hợp lệ' });
    }
  }

  if (payload.effective_to !== undefined && payload.effective_to !== null) {
    if (Number.isNaN(Date.parse(payload.effective_to))) {
      errors.push({ field: 'effective_to', message: 'Ngày kết thúc áp dụng không hợp lệ' });
    } else if (
      payload.effective_from &&
      !Number.isNaN(Date.parse(payload.effective_from)) &&
      Date.parse(payload.effective_to) < Date.parse(payload.effective_from)
    ) {
      errors.push({ field: 'effective_to', message: 'Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu' });
    }
  }

  if (payload.status !== undefined && !['active', 'inactive'].includes(payload.status)) {
    errors.push({ field: 'status', message: 'Trạng thái biểu giá chỉ nhận active hoặc inactive' });
  }

  if (!isUpdate || payload.tiers !== undefined) {
    if (!Array.isArray(payload.tiers) || payload.tiers.length === 0) {
      errors.push({ field: 'tiers', message: 'Biểu giá phải có ít nhất một bậc tiêu thụ' });
    } else {
      const sorted = [...payload.tiers].sort((a, b) => Number(a.tier_order) - Number(b.tier_order));
      for (let i = 0; i < sorted.length; i += 1) {
        const tier = sorted[i];
        const expectedOrder = i + 1;
        if (Number(tier.tier_order) !== expectedOrder) {
          errors.push({ field: `tiers[${i}].tier_order`, message: `Thứ tự bậc phải liên tục, mong đợi bậc ${expectedOrder}` });
          break;
        }

        const minUsage = Number(tier.min_usage);
        const maxUsage = tier.max_usage === null || tier.max_usage === undefined ? null : Number(tier.max_usage);
        const unitPrice = Number(tier.unit_price);

        if (Number.isNaN(minUsage) || minUsage < 0) {
          errors.push({ field: `tiers[${i}].min_usage`, message: 'Mức tối thiểu phải >= 0' });
        }
        if (i === 0 && minUsage !== 0) {
          errors.push({ field: 'tiers[0].min_usage', message: 'Bậc đầu tiên phải bắt đầu từ 0 m³' });
        }
        if (i > 0) {
          const prevMax = Number(sorted[i - 1].max_usage);
          if (minUsage !== prevMax) {
            errors.push({
              field: `tiers[${i}].min_usage`,
              message: `Bậc ${expectedOrder} phải bắt đầu bằng mức tối đa của bậc trước (${prevMax})`,
            });
          }
        }

        const isLast = i === sorted.length - 1;
        if (!isLast && (maxUsage === null || Number.isNaN(maxUsage) || maxUsage <= minUsage)) {
          errors.push({
            field: `tiers[${i}].max_usage`,
            message: `Bậc ${expectedOrder} phải có mức tối đa lớn hơn mức tối thiểu`,
          });
        }
        if (isLast && maxUsage !== null && (Number.isNaN(maxUsage) || maxUsage <= minUsage)) {
          errors.push({
            field: `tiers[${i}].max_usage`,
            message: 'Mức tối đa của bậc cuối phải lớn hơn mức tối thiểu hoặc để null',
          });
        }

        if (Number.isNaN(unitPrice) || unitPrice < 0) {
          errors.push({ field: `tiers[${i}].unit_price`, message: 'Đơn giá phải >= 0' });
        }
      }
    }
  }

  if (errors.length > 0) {
    throw new AppError('Dữ liệu biểu giá không hợp lệ', 400, 'VALIDATION_ERROR', errors);
  }
}

module.exports = {
  validateTariffPayload,
};
