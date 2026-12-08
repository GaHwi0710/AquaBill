using System;
using AquaBill.WinForms.Models;

namespace AquaBill.WinForms.Services
{
    public sealed class EInvoiceIssueResult
    {
        public bool IsConfigured { get; set; }
        public bool Success { get; set; }
        public string ProviderName { get; set; }
        public string Status { get; set; }
        public string LookupCode { get; set; }
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// Điểm mở rộng tích hợp nhà cung cấp Hóa đơn điện tử (HĐĐT) theo NĐ 70/2025/NĐ-CP & TT 32/2025/TT-BTC.
    /// Không phát hành chứng từ thuế hợp pháp nếu chưa cấu hình nhà cung cấp và chứng thư ký số thật.
    /// </summary>
    public interface IEInvoiceProvider
    {
        string ProviderName { get; }
        bool IsConfigured { get; }
        EInvoiceIssueResult IssueEInvoice(Invoice invoice, SystemSettingsModel settings);
        EInvoiceIssueResult CancelEInvoice(Invoice invoice, string reason, SystemSettingsModel settings);
    }

    /// <summary>
    /// Bộ cung cấp mặc định khi doanh nghiệp chưa tích hợp đối tác HĐĐT / chữ ký số thật.
    /// Chặn rõ ràng mọi thao tác xuất HĐĐT thay vì giả lập XML hoặc chữ ký số.
    /// </summary>
    public sealed class UnconfiguredEInvoiceProvider : IEInvoiceProvider
    {
        public string ProviderName
        {
            get { return "CHUA_TICH_HOP"; }
        }

        public bool IsConfigured
        {
            get { return false; }
        }

        public EInvoiceIssueResult IssueEInvoice(Invoice invoice, SystemSettingsModel settings)
        {
            return new EInvoiceIssueResult
            {
                IsConfigured = false,
                Success = false,
                ProviderName = ProviderName,
                Status = "not_issued",
                ErrorMessage = "Hệ thống chưa tích hợp nhà cung cấp Hóa đơn điện tử và chứng thư ký số hợp lệ (NĐ 70/2025/NĐ-CP, TT 32/2025/TT-BTC). Chỉ xuất được Phiếu báo tiền nước nội bộ."
            };
        }

        public EInvoiceIssueResult CancelEInvoice(Invoice invoice, string reason, SystemSettingsModel settings)
        {
            return new EInvoiceIssueResult
            {
                IsConfigured = false,
                Success = false,
                ProviderName = ProviderName,
                Status = "not_issued",
                ErrorMessage = "Chưa cấu hình nhà cung cấp Hóa đơn điện tử để thực hiện hủy hóa đơn điện tử trên hệ thống cơ quan thuế."
            };
        }
    }

    public static class EInvoiceService
    {
        private static IEInvoiceProvider _provider = new UnconfiguredEInvoiceProvider();

        public static IEInvoiceProvider CurrentProvider
        {
            get { return _provider ?? (_provider = new UnconfiguredEInvoiceProvider()); }
        }

        public static void RegisterProvider(IEInvoiceProvider provider)
        {
            _provider = provider ?? new UnconfiguredEInvoiceProvider();
        }
    }
}
