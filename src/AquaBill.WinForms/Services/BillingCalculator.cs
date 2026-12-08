using System;
using System.Collections.Generic;
using System.Linq;
using AquaBill.WinForms.Models;

namespace AquaBill.WinForms.Services
{
    public static class BillingCalculator
    {
        public static BillingPreviewResult CalculateWaterBill(decimal consumption, WaterTariff tariff)
        {
            if (consumption < 0m)
            {
                throw new ArgumentException("Lượng nước tiêu thụ phải >= 0.");
            }
            if (tariff == null || tariff.Tiers == null || tariff.Tiers.Count == 0)
            {
                throw new InvalidOperationException("Chưa cấu hình biểu giá bậc thang đang hiệu lực.");
            }
            if (tariff.TaxRate < 0m || tariff.TaxRate > 1m || tariff.EnvFeeRate < 0m || tariff.EnvFeeRate > 1m)
            {
                throw new ArgumentException("Thuế GTGT và phí BVMT phải nằm trong khoảng 0 đến 1 (ví dụ 0.05 cho 5%).");
            }

            List<TariffTier> sorted = tariff.Tiers.OrderBy(t => t.TierOrder).ToList();
            string tierErr = ValidateContiguousTiers(sorted);
            if (!string.IsNullOrEmpty(tierErr))
            {
                throw new InvalidOperationException("Biểu giá không hợp lệ: " + tierErr);
            }

            List<InvoiceDetail> details = new List<InvoiceDetail>();
            decimal remaining = consumption;
            decimal waterAmount = 0m;

            foreach (TariffTier tier in sorted)
            {
                if (remaining <= 0m) break;

                decimal capacity = tier.MaxUsage.HasValue
                    ? Math.Max(0m, tier.MaxUsage.Value - tier.MinUsage)
                    : decimal.MaxValue;

                decimal qty = Math.Min(remaining, capacity);
                if (qty > 0m)
                {
                    decimal amt = Math.Round(qty * tier.UnitPrice, 0, MidpointRounding.AwayFromZero);
                    waterAmount += amt;
                    remaining -= qty;

                    string label;
                    if (!tier.MaxUsage.HasValue)
                    {
                        label = string.Format("Trên {0:0.##} m³", tier.MinUsage);
                    }
                    else if (tier.MinUsage == 0m)
                    {
                        label = string.Format("0 - {0:0.##} m³", tier.MaxUsage.Value);
                    }
                    else
                    {
                        label = string.Format("Trên {0:0.##} - {1:0.##} m³", tier.MinUsage, tier.MaxUsage.Value);
                    }

                    details.Add(new InvoiceDetail
                    {
                        TierOrder = tier.TierOrder,
                        RangeLabel = label,
                        Quantity = qty,
                        UnitPrice = tier.UnitPrice,
                        Amount = amt
                    });
                }
            }

            decimal taxAmount = Math.Round(waterAmount * tariff.TaxRate, 0, MidpointRounding.AwayFromZero);
            decimal envFeeAmount = Math.Round(waterAmount * tariff.EnvFeeRate, 0, MidpointRounding.AwayFromZero);
            decimal totalAmount = waterAmount + taxAmount + envFeeAmount;

            return new BillingPreviewResult
            {
                Consumption = consumption,
                TariffId = tariff.Id,
                TariffCode = tariff.TariffCode,
                TariffName = tariff.TariffName,
                WaterAmount = waterAmount,
                TaxRate = tariff.TaxRate,
                TaxAmount = taxAmount,
                EnvFeeRate = tariff.EnvFeeRate,
                EnvFeeAmount = envFeeAmount,
                TotalAmount = totalAmount,
                Details = details
            };
        }

        public static decimal ComputeConsumption(decimal prev, decimal curr, string readingType, decimal? maxScale)
        {
            return ComputeConsumption(prev, curr, readingType, maxScale, 0m);
        }

        public static decimal ComputeConsumption(decimal prev, decimal curr, string readingType, decimal? maxScale, decimal replacementOldConsumption)
        {
            if (prev < 0m || curr < 0m)
            {
                throw new ArgumentException("Chỉ số nước không được âm.");
            }
            if (replacementOldConsumption < 0m)
            {
                throw new ArgumentException("Sản lượng cộng dồn đồng hồ cũ không được âm.");
            }

            if (string.IsNullOrEmpty(readingType) || readingType == "normal")
            {
                if (curr < prev)
                {
                    throw new ArgumentException("Chỉ số cuối kỳ phải lớn hơn hoặc bằng chỉ số đầu kỳ (trừ trường hợp quay vòng/thay đồng hồ).");
                }
                return curr - prev;
            }

            if (readingType == "rollover")
            {
                if (curr >= prev) return curr - prev;
                if (!maxScale.HasValue || maxScale.Value <= prev)
                {
                    throw new ArgumentException("Cần nhập ngưỡng quay vòng đồng hồ hợp lệ (lớn hơn chỉ số đầu kỳ).");
                }
                return (maxScale.Value - prev) + curr;
            }

            if (readingType == "replacement")
            {
                if (replacementOldConsumption > 0m)
                {
                    if (curr < prev)
                    {
                        throw new ArgumentException("Chỉ số đồng hồ mới không được nhỏ hơn chỉ số bàn giao.");
                    }
                    return (curr - prev) + replacementOldConsumption;
                }
                return curr >= prev ? (curr - prev) : curr;
            }

            if (readingType == "broken_estimate")
            {
                return curr >= prev ? (curr - prev) : curr;
            }

            throw new ArgumentException("Loại ghi chỉ số không hợp lệ.");
        }

        public static string ValidateContiguousTiers(List<TariffTier> tiers)
        {
            if (tiers == null || tiers.Count == 0)
            {
                return "Biểu giá phải có ít nhất 1 bậc tiêu thụ.";
            }

            List<TariffTier> sorted = tiers.OrderBy(t => t.TierOrder).ToList();
            if (sorted[0].MinUsage != 0m)
            {
                return "Bậc đầu tiên phải bắt đầu từ 0 m³.";
            }

            for (int i = 0; i < sorted.Count; i++)
            {
                TariffTier t = sorted[i];
                if (t.UnitPrice < 0m) return "Đơn giá không được âm.";
                if (t.MaxUsage.HasValue && t.MaxUsage.Value <= t.MinUsage)
                {
                    return string.Format("Bậc {0}: Mức trên phải lớn hơn mức dưới.", t.TierOrder);
                }
                if (i < sorted.Count - 1)
                {
                    if (!t.MaxUsage.HasValue)
                    {
                        return "Chỉ bậc cuối cùng mới được để trống mức trên (không giới hạn).";
                    }
                    if (sorted[i + 1].MinUsage != t.MaxUsage.Value)
                    {
                        return string.Format("Bậc {0} và Bậc {1} phải liên tục (mức dưới bậc sau = mức trên bậc trước).", t.TierOrder, sorted[i + 1].TierOrder);
                    }
                }
            }
            return null;
        }
    }
}
