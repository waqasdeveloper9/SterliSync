using Core.Domain.Common;
using Core.Domain.Enums;

namespace Core.Domain.Entities;

public sealed class SupplierConnection : TenantEntity
{
    public SupplierProviderType ProviderType { get; set; }
    public required string DisplayName { get; set; }
    public string? ShopOrFeedUrl { get; set; }
    public string EncryptedCredentials { get; set; } = string.Empty;
    public SupplierDispatchMode DispatchMode { get; set; } = SupplierDispatchMode.SemiManual1Click;
    public bool IsVatIncluded { get; set; } = true;
    public decimal DefaultShippingCostGbp { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ChannelConnection : TenantEntity
{
    public SalesChannelType ChannelType { get; set; } = SalesChannelType.EbayUk;
    public required string StoreName { get; set; }
    public string MarketplaceId { get; set; } = "EBAY_GB";
    public string EncryptedOAuthTokens { get; set; } = string.Empty;
    public DateTimeOffset? RefreshTokenExpiresUtc { get; set; }
    public bool AutoResponderEnabled { get; set; }
    public string? AutoResponderTemplate { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class EbayBusinessProfile : TenantEntity
{
    public Guid ChannelConnectionId { get; set; }
    public required string MerchantLocationKey { get; set; }
    public required string UkPostcode { get; set; }
    public string? FulfillmentPolicyId { get; set; }
    public string? ReturnPolicyId { get; set; }
    public string? PaymentPolicyId { get; set; }
}

public sealed class SupplierItem : TenantEntity
{
    public Guid SupplierConnectionId { get; set; }
    public required string ExternalVariantId { get; set; }
    public required string SupplierSku { get; set; }
    public string? BarcodeEan { get; set; }
    public required string Title { get; set; }
    public decimal WholesalePriceGbp { get; set; }
    public int RawStockQty { get; set; }
    public int ReservedQty { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// PostgreSQL xmin optimistic concurrency token to prevent multi-store oversell races.
    /// </summary>
    public uint RowVersion { get; set; }
}

public sealed class ProductListing : TenantEntity
{
    public Guid ChannelConnectionId { get; set; }
    public Guid SupplierItemId { get; set; }
    public required string EbaySku { get; set; }
    public int PackSize { get; set; } = 1;
    public int SafetyBuffer { get; set; } = 2;
    public string? EbayCategoryId { get; set; }
    public decimal CategoryFvfPercent { get; set; } = 11.9m;
    public decimal AdRatePercent { get; set; }
    public decimal ReturnsBufferPercent { get; set; } = 2.0m;
    public decimal MinMarginPercent { get; set; } = 15.0m;
    public decimal TargetPriceGbp { get; set; }
    public int LastSyncedQty { get; set; }
    public string? OfferId { get; set; }
    public string? EbayListingId { get; set; }
    public ListingSyncStatus SyncStatus { get; set; } = ListingSyncStatus.Draft;
}

public sealed class CarrierMapping : TenantEntity
{
    public required string SupplierNamePattern { get; set; }
    public required string EbayCarrierCode { get; set; }
}
