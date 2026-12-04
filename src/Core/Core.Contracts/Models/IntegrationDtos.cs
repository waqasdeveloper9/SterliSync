using Core.Domain.Enums;

namespace Core.Contracts.Models;

public sealed record SupplierCatalogItemDto(
    string ExternalVariantId,
    string SupplierSku,
    string? BarcodeEan,
    string Title,
    decimal WholesalePriceGbp,
    int RawStockQty);

public sealed record SupplierStockUpdateDto(
    string ExternalVariantId,
    decimal WholesalePriceGbp,
    int RawStockQty);

public sealed record DispatchOrderRequest(
    Guid EbayOrderId,
    string ExternalVariantId,
    int Quantity,
    string RecipientName,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string Postcode,
    string CountryCode);

public sealed record DispatchOrderResult(
    bool Succeeded,
    string? SupplierOrderRef,
    decimal? ActualCostGbp,
    string? ErrorMessage);

public sealed record SupplierTrackingDto(
    string SupplierOrderRef,
    string TrackingNumber,
    string RawCarrierName,
    DateTimeOffset DispatchedUtc);

public sealed record ChannelListingPublishRequest(
    string EbaySku,
    string Title,
    string Description,
    string CategoryId,
    decimal PriceGbp,
    int SafeQuantity,
    IReadOnlyDictionary<string, string> ItemSpecifics,
    string FulfillmentPolicyId,
    string ReturnPolicyId,
    string PaymentPolicyId,
    string MerchantLocationKey);

public sealed record ChannelListingPublishResult(
    bool Succeeded,
    string? OfferId,
    string? ListingId,
    string? ErrorMessage);

public sealed record ChannelOrderDto(
    string EbayOrderId,
    string BuyerUsername,
    string EbaySku,
    int Quantity,
    decimal TotalPaidGbp,
    DateTimeOffset OrderedUtc,
    string RecipientName,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string Postcode,
    string CountryCode);

public sealed record AuditFindingDto(
    AuditRuleCode RuleCode,
    AlertSeverity Severity,
    string ReferenceId,
    string Description,
    string SuggestedActionType,
    string? SuggestedPayloadJson);
