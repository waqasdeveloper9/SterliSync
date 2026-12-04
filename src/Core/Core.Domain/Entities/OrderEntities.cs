using Core.Domain.Common;
using Core.Domain.Enums;

namespace Core.Domain.Entities;

public sealed class EbayOrder : TenantEntity
{
    public Guid ChannelConnectionId { get; set; }
    public required string EbayOrderId { get; set; }
    public OrderFulfillmentStatus OrderStatus { get; set; } = OrderFulfillmentStatus.PendingDispatch;
    public required string BuyerUsername { get; set; }
    public decimal TotalPaidGbp { get; set; }
    public DateTimeOffset OrderedUtc { get; set; }
}

public sealed class SupplierDispatch : TenantEntity
{
    public Guid EbayOrderId { get; set; }
    public Guid SupplierConnectionId { get; set; }
    public SupplierDispatchMode DispatchMode { get; set; }
    public string? SupplierOrderRef { get; set; }
    public decimal? ActualCostGbp { get; set; }
    public string? SupplierInvoiceRef { get; set; }
    public string? TrackingNumber { get; set; }
    public string? CarrierCode { get; set; }
    public DateTimeOffset? TrackingPushedToEbayUtc { get; set; }
    public OrderFulfillmentStatus Status { get; set; } = OrderFulfillmentStatus.PendingDispatch;
}

public sealed class BuyerMessageLog : TenantEntity
{
    public Guid EbayOrderId { get; set; }
    public required string MessageType { get; set; }
    public required string BodyPreview { get; set; }
    public DateTimeOffset SentUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class SyncCursor : TenantEntity
{
    public Guid ConnectionId { get; set; }
    public required string SyncType { get; set; }
    public DateTimeOffset? LastSuccessfulSyncUtc { get; set; }
    public int ConsecutiveFailures { get; set; }
    public CircuitState CircuitState { get; set; } = CircuitState.Closed;
    public DateTimeOffset? NextRetryUtc { get; set; }
    public string? LastErrorMessage { get; set; }
}
