const { AppError } = require('../utils/apiResponse');

/**
 * Calculate tiered water billing amount from consumption and an active tariff.
 * Integration bridge between Tariff/Invoice APIs and the Water Billing Algorithm.
 *
 * @param {number} consumption - Water consumption in m3 (>= 0).
 * @param {object} tariff - Tariff object containing `tiers`, `tax_rate`, `env_fee_rate`.
 * @returns {object} Breakdown per tier and total amounts.
 */
function calculateWaterBill(consumption, tariff) {
  const usage = Number(consumption);
  if (Number.isNaN(usage) || usage < 0) {
    throw new AppError('Lượng nước tiêu thụ không hợp lệ (phải >= 0)', 400, 'INVALID_CONSUMPTION');
  }

  if (!tariff || !Array.isArray(tariff.tiers) || tariff.tiers.length === 0) {
    throw new AppError('Biểu giá không hợp lệ hoặc chưa có bậc tiêu thụ', 422, 'MISSING_TARIFF_TIERS');
  }

  const sortedTiers = [...tariff.tiers].sort((a, b) => Number(a.tier_order) - Number(b.tier_order));
  const details = [];
  let remaining = usage;
  let waterAmount = 0;

  for (const tier of sortedTiers) {
    if (remaining <= 0) break;

    const minUsage = Number(tier.min_usage);
    const maxUsage = tier.max_usage === null || tier.max_usage === undefined ? null : Number(tier.max_usage);
    const unitPrice = Number(tier.unit_price);

    const tierCapacity = maxUsage === null ? Infinity : Math.max(0, maxUsage - minUsage);
    const tierQuantity = Math.min(remaining, tierCapacity);

    if (tierQuantity > 0) {
      const amount = Math.round(tierQuantity * unitPrice);
      waterAmount += amount;
      remaining -= tierQuantity;

      const rangeLabel =
        maxUsage === null
          ? `Trên ${minUsage} m³`
          : minUsage === 0
            ? `0 - ${maxUsage} m³`
            : `Trên ${minUsage} - ${maxUsage} m³`;

      details.push({
        tier_order: Number(tier.tier_order),
        range_label: rangeLabel,
        quantity: tierQuantity,
        unit_price: unitPrice,
        amount,
      });
    }
  }

  const taxRate = Number(tariff.tax_rate ?? 0);
  const envFeeRate = Number(tariff.env_fee_rate ?? 0);

  const taxAmount = Math.round(waterAmount * taxRate);
  const envFeeAmount = Math.round(waterAmount * envFeeRate);
  const totalAmount = waterAmount + taxAmount + envFeeAmount;

  return {
    consumption: usage,
    tariff_id: tariff.id || null,
    tariff_code: tariff.code || null,
    tariff_name: tariff.name || null,
    water_amount: waterAmount,
    tax_rate: taxRate,
    tax_amount: taxAmount,
    env_fee_rate: envFeeRate,
    env_fee_amount: envFeeAmount,
    total_amount: totalAmount,
    details,
  };
}

module.exports = {
  calculateWaterBill,
};
