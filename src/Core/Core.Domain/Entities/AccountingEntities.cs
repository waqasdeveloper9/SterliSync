using Core.Domain.Common;
using Core.Domain.Enums;

namespace Core.Domain.Entities;

public sealed class UkTaxProfile : TenantEntity
{
    public string TaxYear { get; set; } = "2026/27";
    public bool IsVatRegistered { get; set; }
    public bool IsScottishTaxpayer { get; set; }
    public decimal OtherTaxableIncomeGbp { get; set; }
    public decimal MtdThresholdGbp { get; set; } = 50000m;
}

/// <summary>
/// Append-only accounting entry. Never update or delete posted rows; emit Adjustment entries instead.
/// </summary>
public sealed class FinancialLedgerEntry : TenantEntity
{
    public Guid ChannelConnectionId { get; set; }
    public required string ExternalTransactionId { get; set; }
    public string? EbayOrderRef { get; set; }
    public LedgerEntryType EntryType { get; set; }
    public decimal AmountGbp { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset BookedUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class PayoutBatch : TenantEntity
{
    public Guid ChannelConnectionId { get; set; }
    public required string PayoutId { get; set; }
    public decimal PayoutAmountGbp { get; set; }
    public DateTimeOffset PayoutDateUtc { get; set; }
    public bool IsReconciled { get; set; }
}

public sealed class OverheadExpense : TenantEntity
{
    public required string Category { get; set; }
    public required string Description { get; set; }
    public decimal AmountGbp { get; set; }
    public DateOnly ExpenseDate { get; set; }
    public string? ReceiptRef { get; set; }
}

public sealed class AuditIssue : TenantEntity
{
    public AuditRuleCode RuleCode { get; set; }
    public AlertSeverity Severity { get; set; }
    public required string ReferenceId { get; set; }
    public required string Description { get; set; }
    public required string SuggestedActionType { get; set; }
    public string? SuggestedPayloadJson { get; set; }
    public AuditIssueStatus Status { get; set; } = AuditIssueStatus.Open;
    public DateTimeOffset? ResolvedUtc { get; set; }
}

public sealed class SystemAlert : TenantEntity
{
    public required string AlertType { get; set; }
    public AlertSeverity Severity { get; set; }
    public required string Message { get; set; }
    public bool IsRead { get; set; }
}
