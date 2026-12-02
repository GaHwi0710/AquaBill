export function formatCurrency(amount) {
  const num = Number(amount || 0);
  return `${new Intl.NumberFormat('vi-VN').format(Math.round(num))} đ`;
}

export function formatVolume(m3) {
  const num = Number(m3 || 0);
  return `${new Intl.NumberFormat('vi-VN').format(num)} m³`;
}

export function formatDate(dateStr) {
  if (!dateStr) return '—';
  const d = new Date(dateStr);
  if (Number.isNaN(d.getTime())) return dateStr;
  return d.toLocaleDateString('vi-VN');
}

/**
 * Client-side tiered water billing helper (mirrors backend billingIntegrationService).
 */
export function calculateTieredWaterBill(consumption, tariff) {
  const usage = Math.max(0, Number(consumption || 0));
  if (!tariff || !Array.isArray(tariff.tiers) || tariff.tiers.length === 0) {
    return {
      consumption: usage,
      water_amount: 0,
      tax_amount: 0,
      env_fee_amount: 0,
      total_amount: 0,
      details: [],
    };
  }

  const sortedTiers = [...tariff.tiers].sort((a, b) => Number(a.tier_order) - Number(b.tier_order));
  let remaining = usage;
  let waterAmount = 0;
  const details = [];

  for (const tier of sortedTiers) {
    if (remaining <= 0) break;
    const min = Number(tier.min_usage);
    const max = tier.max_usage === null || tier.max_usage === undefined ? null : Number(tier.max_usage);
    const price = Number(tier.unit_price);
    const cap = max === null ? Infinity : Math.max(0, max - min);
    const qty = Math.min(remaining, cap);

    if (qty > 0) {
      const amount = Math.round(qty * price);
      waterAmount += amount;
      remaining -= qty;
      details.push({
        tier_order: tier.tier_order,
        range_label: max === null ? `Trên ${min} m³` : min === 0 ? `0 - ${max} m³` : `Trên ${min} - ${max} m³`,
        quantity: qty,
        unit_price: price,
        amount,
      });
    }
  }

  const taxAmount = Math.round(waterAmount * Number(tariff.tax_rate ?? 0.05));
  const envFeeAmount = Math.round(waterAmount * Number(tariff.env_fee_rate ?? 0.1));
  const totalAmount = waterAmount + taxAmount + envFeeAmount;

  return {
    consumption: usage,
    water_amount: waterAmount,
    tax_amount: taxAmount,
    env_fee_amount: envFeeAmount,
    total_amount: totalAmount,
    details,
  };
}
