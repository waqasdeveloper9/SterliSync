using Core.Contracts.Models;
using Core.Domain.Enums;

namespace Core.Contracts.Interfaces;

/// <summary>
/// Port implemented by every isolated supplier adapter (CJ, Shopify, CSV, future Avasam).
/// </summary>
public interface ISupplierAdapter
{
    SupplierProviderType ProviderType { get; }

    Task<IReadOnlyList<SupplierCatalogItemDto>> FetchCatalogAsync(
        Guid supplierConnectionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SupplierStockUpdateDto>> FetchStockUpdatesAsync(
        Guid supplierConnectionId,
        DateTimeOffset? sinceUtc,
        CancellationToken cancellationToken = default);

    Task<DispatchOrderResult> SubmitOrderAsync(
        Guid supplierConnectionId,
        DispatchOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<SupplierTrackingDto?> FetchTrackingAsync(
        Guid supplierConnectionId,
        string supplierOrderRef,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Port implemented by sales channels (eBay UK now; Amazon UK / Shopify channel later).
/// </summary>
public interface IChannelAdapter
{
    SalesChannelType ChannelType { get; }

    Task<ChannelListingPublishResult> PublishListingAsync(
        Guid channelConnectionId,
        ChannelListingPublishRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> UpdatePriceAndStockAsync(
        Guid channelConnectionId,
        string ebaySku,
        string? offerId,
        decimal priceGbp,
        int safeQuantity,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChannelOrderDto>> PullOrdersAsync(
        Guid channelConnectionId,
        DateTimeOffset sinceUtc,
        CancellationToken cancellationToken = default);

    Task<bool> PushTrackingAsync(
        Guid channelConnectionId,
        string ebayOrderId,
        string ebayCarrierCode,
        string trackingNumber,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Unified self-auditing rule contract executed on both live ingestion and nightly sweeps.
/// </summary>
public interface IAuditRuleEngine
{
    Task<IReadOnlyList<AuditFindingDto>> EvaluateAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Encrypts and decrypts OAuth refresh tokens and supplier API credentials at rest.
/// </summary>
public interface ISecretProtector
{
    string Encrypt(string plaintext);
    string Decrypt(string ciphertext);
}

/// <summary>
/// Ambient tenant scope used by EF Core global query filters to enforce tenant isolation.
/// </summary>
public interface ITenantContext
{
    Guid? CurrentTenantId { get; }
}
