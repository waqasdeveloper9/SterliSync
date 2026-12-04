namespace Core.Domain.Enums;

/// <summary>
/// Access roles within a single tenant workspace.
/// </summary>
public enum TenantRole
{
    Owner = 1,
    TechLead = 2
}

/// <summary>
/// Supported B2B supplier integration providers.
/// </summary>
public enum SupplierProviderType
{
    CJdropshipping = 1,
    Shopify = 2,
    CsvFeed = 3,
    Avasam = 4
}

/// <summary>
/// How orders are financially placed on the supplier portal.
/// </summary>
public enum SupplierDispatchMode
{
    ApiAutoWallet = 1,
    CsvBatchExport = 2,
    SemiManual1Click = 3
}

/// <summary>
/// Supported sales channel marketplaces.
/// </summary>
public enum SalesChannelType
{
    EbayUk = 1
}

/// <summary>
/// Synchronization status for a mapped product listing.
/// </summary>
public enum ListingSyncStatus
{
    Draft = 0,
    Active = 1,
    PausedZeroStock = 2,
    KillSwitchZeroed = 3,
    MarginBlocked = 4,
    Error = 5
}

/// <summary>
/// Circuit breaker state for resilient external supplier/channel syncs.
/// </summary>
public enum CircuitState
{
    Closed = 0,
    Open = 1,
    HalfOpen = 2
}

/// <summary>
/// Lifecycle status for an order captured from a sales channel.
/// </summary>
public enum OrderFulfillmentStatus
{
    PendingDispatch = 0,
    QueuedInBatch = 1,
    DispatchedToSupplier = 2,
    TrackingSynced = 3,
    Completed = 4,
    CancelledOrRefunded = 5,
    OnHold = 6
}

/// <summary>
/// Append-only accounting ledger entry classifications.
/// </summary>
public enum LedgerEntryType
{
    Sale = 1,
    Fee = 2,
    FeeVat = 3,
    RegulatoryFee = 4,
    AdFee = 5,
    Refund = 6,
    Cogs = 7,
    ShippingLabel = 8,
    Adjustment = 9
}

/// <summary>
/// Self-audit rule identifiers shared between live ingestion and nightly audits.
/// </summary>
public enum AuditRuleCode
{
    PayoutMismatch = 1,
    FeeSpike = 2,
    MissingCogs = 3,
    LowMargin = 4,
    UnmatchedRefund = 5
}

/// <summary>
/// Severity levels for self-audit issues and system alerts.
/// </summary>
public enum AlertSeverity
{
    Info = 1,
    Warning = 2,
    Critical = 3
}

/// <summary>
/// Resolution state for flagged self-audit records.
/// </summary>
public enum AuditIssueStatus
{
    Open = 0,
    ApprovedFixed = 1,
    Dismissed = 2
}
