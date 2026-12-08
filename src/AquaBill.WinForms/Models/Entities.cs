using System;
using System.Collections.Generic;

namespace AquaBill.WinForms.Models
{
    public class UserInfo
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public int RoleId { get; set; }
        public string RoleCode { get; set; }
        public string RoleLabel { get; set; }
        public string Status { get; set; }
        public DateTime? LastLogin { get; set; }
        public int FailedLoginCount { get; set; }
        public DateTime? LockedUntil { get; set; }
        public bool MustChangePassword { get; set; }
    }

    public class CustomerType
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
    }

    public class Customer
    {
        public int Id { get; set; }
        public string CustomerCode { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string TaxCode { get; set; }
        public string CitizenId { get; set; }
        public int CustomerTypeId { get; set; }
        public string CustomerTypeName { get; set; }
        public DateTime RegisteredAt { get; set; }
        public string Status { get; set; }
    }

    public class WaterMeter
    {
        public int Id { get; set; }
        public string MeterCode { get; set; }
        public string SerialNumber { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public DateTime InstalledAt { get; set; }
        public decimal InitialReading { get; set; }
        public decimal LastReading { get; set; }
        public string Status { get; set; }
        public string Note { get; set; }
    }

    public class BillingPeriod
    {
        public int Id { get; set; }
        public string PeriodCode { get; set; }
        public string PeriodName { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; }
    }

    public class MeterReading
    {
        public int Id { get; set; }
        public int WaterMeterId { get; set; }
        public string MeterCode { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public int CustomerTypeId { get; set; }
        public int BillingPeriodId { get; set; }
        public string Period { get; set; }
        public decimal PreviousReading { get; set; }
        public decimal CurrentReading { get; set; }
        public decimal ReplacementOldConsumption { get; set; }
        public decimal Consumption { get; set; }
        public string ReadingType { get; set; }
        public decimal? MeterMaxScale { get; set; }
        public DateTime ReadingDate { get; set; }
        public string StaffName { get; set; }
        public bool Invoiced { get; set; }
        public bool IsVoided { get; set; }
        public string VoidReason { get; set; }
        public DateTime? VoidedAt { get; set; }
        public string Note { get; set; }
    }

    public class MeterReplacement
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public int OldMeterId { get; set; }
        public int NewMeterId { get; set; }
        public DateTime ReplacedAt { get; set; }
        public decimal OldLastBilledReading { get; set; }
        public decimal OldFinalReading { get; set; }
        public decimal OldUnbilledConsumption { get; set; }
        public decimal NewInitialReading { get; set; }
        public int? ConsumedInReadingId { get; set; }
        public string Reason { get; set; }
    }

    public class TariffTier
    {
        public int Id { get; set; }
        public int TariffId { get; set; }
        public int TierOrder { get; set; }
        public decimal MinUsage { get; set; }
        public decimal? MaxUsage { get; set; }
        public decimal UnitPrice { get; set; }
    }

    public class WaterTariff
    {
        public int Id { get; set; }
        public string TariffCode { get; set; }
        public string TariffName { get; set; }
        public int CustomerTypeId { get; set; }
        public string CustomerTypeName { get; set; }
        public decimal TaxRate { get; set; }
        public decimal EnvFeeRate { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public string Status { get; set; }
        public string ApprovalStatus { get; set; }
        public int? CreatedBy { get; set; }
        public string CreatedByName { get; set; }
        public int? ApprovedBy { get; set; }
        public string ApprovedByName { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string ApprovalNote { get; set; }
        public List<TariffTier> Tiers { get; set; }

        public WaterTariff()
        {
            ApprovalStatus = "approved";
            Tiers = new List<TariffTier>();
        }
    }

    public class InvoiceDetail
    {
        public int TierOrder { get; set; }
        public string RangeLabel { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Amount { get; set; }
    }

    public class BillingPreviewResult
    {
        public decimal Consumption { get; set; }
        public int TariffId { get; set; }
        public string TariffCode { get; set; }
        public string TariffName { get; set; }
        public decimal WaterAmount { get; set; }
        public decimal TaxRate { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal EnvFeeRate { get; set; }
        public decimal EnvFeeAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public List<InvoiceDetail> Details { get; set; }

        public BillingPreviewResult()
        {
            Details = new List<InvoiceDetail>();
        }
    }

    public class Invoice
    {
        public int Id { get; set; }
        public string InvoiceCode { get; set; }
        public int CustomerId { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string CustomerAddress { get; set; }
        public string CustomerTaxCode { get; set; }
        public string CustomerCitizenId { get; set; }
        public string CustomerTypeName { get; set; }
        public int MeterReadingId { get; set; }
        public int BillingPeriodId { get; set; }
        public string Period { get; set; }
        public int TariffId { get; set; }
        public string TariffCode { get; set; }
        public decimal PreviousReading { get; set; }
        public decimal CurrentReading { get; set; }
        public decimal Consumption { get; set; }
        public decimal WaterAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal EnvFeeAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime? DueDate { get; set; }
        public string Status { get; set; }
        public string ApprovalStatus { get; set; }
        public int? CreatedBy { get; set; }
        public int? CancelRequestedBy { get; set; }
        public string CancelRequestedByName { get; set; }
        public DateTime? CancelRequestedAt { get; set; }
        public string CancelReason { get; set; }
        public int? CancelApprovedBy { get; set; }
        public string CancelApprovedByName { get; set; }
        public DateTime? CancelApprovedAt { get; set; }
        public string EInvoiceProvider { get; set; }
        public string EInvoiceStatus { get; set; }
        public string EInvoiceLookupCode { get; set; }
        public string Note { get; set; }
        public List<InvoiceDetail> Details { get; set; }

        public Invoice()
        {
            ApprovalStatus = "approved";
            EInvoiceStatus = "not_issued";
            Details = new List<InvoiceDetail>();
        }
    }

    public class Payment
    {
        public int Id { get; set; }
        public string TransactionCode { get; set; }
        public int InvoiceId { get; set; }
        public string InvoiceCode { get; set; }
        public string CustomerName { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public DateTime PaidAt { get; set; }
        public string CollectorName { get; set; }
        public string Note { get; set; }
    }

    public class DebtRow
    {
        public int InvoiceId { get; set; }
        public string InvoiceCode { get; set; }
        public string CustomerCode { get; set; }
        public string CustomerName { get; set; }
        public string CustomerPhone { get; set; }
        public string CustomerTypeName { get; set; }
        public string Period { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public DateTime? DueDate { get; set; }
        public string Status { get; set; }
        public int OverdueDays { get; set; }
    }

    public class RevenueRow
    {
        public string Period { get; set; }
        public string CustomerTypeName { get; set; }
        public int InvoiceCount { get; set; }
        public decimal TotalConsumption { get; set; }
        public decimal TotalWaterAmount { get; set; }
        public decimal TotalTaxAmount { get; set; }
        public decimal TotalEnvFeeAmount { get; set; }
        public decimal TotalBilled { get; set; }
        public decimal TotalCollected { get; set; }
        public decimal TotalOutstanding { get; set; }
    }

    public class DashboardSummary
    {
        public int TotalCustomers { get; set; }
        public int TotalMeters { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalDebt { get; set; }
        public int UnpaidInvoices { get; set; }
        public int OverdueInvoices { get; set; }
        public decimal TotalConsumption { get; set; }
    }

    public class SystemSettingsModel
    {
        public string CompanyName { get; set; }
        public string TaxCode { get; set; }
        public string Hotline { get; set; }
        public string Address { get; set; }
        public decimal DefaultVat { get; set; }
        public decimal DefaultEnvFee { get; set; }
        public int DueDays { get; set; }
        public decimal AnomalyThresholdMultiplier { get; set; }
        public bool EnableAnomalyWarning { get; set; }
        public bool EnableMakerChecker { get; set; }
        public bool AllowRememberPassword { get; set; }
        public int MaxLoginFailedAttempts { get; set; }
        public int LockoutMinutes { get; set; }
        public int Pbkdf2Iterations { get; set; }
        public int SqlCommandTimeoutSeconds { get; set; }
    }

    public class ActivityLog
    {
        public long Id { get; set; }
        public string ActorName { get; set; }
        public string UserRole { get; set; }
        public string Action { get; set; }
        public string EntityType { get; set; }
        public string EntityId { get; set; }
        public string Summary { get; set; }
        public string Details { get; set; }
        public string MachineName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PeriodMetricRow
    {
        public string Period { get; set; }
        public decimal Billed { get; set; }
        public decimal Collected { get; set; }
        public decimal Consumption { get; set; }
    }

    public class CustomerGroupStat
    {
        public string TypeCode { get; set; }
        public string TypeName { get; set; }
        public int CustomerCount { get; set; }
    }

    public class ConsumptionAnomalyCheckResult
    {
        public bool IsAnomaly { get; set; }
        public decimal CurrentConsumption { get; set; }
        public decimal AveragePrevious { get; set; }
        public decimal ThresholdMultiplier { get; set; }
        public int ValidHistoryCount { get; set; }
        public string WarningMessage { get; set; }
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; }
        public int TotalCount { get; set; }
        public int PageIndex { get; set; }
        public int PageSize { get; set; }

        public PagedResult()
        {
            Items = new List<T>();
        }
    }
}
