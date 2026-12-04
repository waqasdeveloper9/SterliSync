using Core.Contracts.Interfaces;
using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>
/// Multi-tenant PostgreSQL DbContext enforcing 4 isolated module schemas,
/// global tenant query filters, unique idempotency keys, and xmin concurrency.
/// </summary>
public sealed class AppDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    // identity schema
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();
    public DbSet<SecurityAuditLog> SecurityAuditLogs => Set<SecurityAuditLog>();

    // catalog schema
    public DbSet<SupplierConnection> SupplierConnections => Set<SupplierConnection>();
    public DbSet<ChannelConnection> ChannelConnections => Set<ChannelConnection>();
    public DbSet<EbayBusinessProfile> EbayBusinessProfiles => Set<EbayBusinessProfile>();
    public DbSet<SupplierItem> SupplierItems => Set<SupplierItem>();
    public DbSet<ProductListing> ProductListings => Set<ProductListing>();
    public DbSet<CarrierMapping> CarrierMappings => Set<CarrierMapping>();

    // orders schema
    public DbSet<EbayOrder> EbayOrders => Set<EbayOrder>();
    public DbSet<SupplierDispatch> SupplierDispatches => Set<SupplierDispatch>();
    public DbSet<BuyerMessageLog> BuyerMessagesLog => Set<BuyerMessageLog>();
    public DbSet<SyncCursor> SyncCursors => Set<SyncCursor>();

    // accounting schema
    public DbSet<UkTaxProfile> UkTaxProfiles => Set<UkTaxProfile>();
    public DbSet<FinancialLedgerEntry> FinancialLedgerEntries => Set<FinancialLedgerEntry>();
    public DbSet<PayoutBatch> PayoutBatches => Set<PayoutBatch>();
    public DbSet<OverheadExpense> OverheadExpenses => Set<OverheadExpense>();
    public DbSet<AuditIssue> AuditIssues => Set<AuditIssue>();
    public DbSet<SystemAlert> SystemAlerts => Set<SystemAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureIdentitySchema(modelBuilder);
        ConfigureCatalogSchema(modelBuilder);
        ConfigureOrdersSchema(modelBuilder);
        ConfigureAccountingSchema(modelBuilder);
        ApplyTenantFilters(modelBuilder);
    }

    private static void ConfigureIdentitySchema(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>(b =>
        {
            b.ToTable("tenants", "identity");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("users", "identity");
            b.HasKey(x => x.Id);
            b.Property(x => x.Email).HasMaxLength(320).IsRequired();
            b.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<TenantMembership>(b =>
        {
            b.ToTable("tenant_memberships", "identity");
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<SecurityAuditLog>(b =>
        {
            b.ToTable("security_audit_logs", "identity");
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.TenantId, x.CreatedUtc });
        });
    }

    private static void ConfigureCatalogSchema(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SupplierConnection>(b =>
        {
            b.ToTable("supplier_connections", "catalog");
            b.HasKey(x => x.Id);
            b.Property(x => x.DefaultShippingCostGbp).HasPrecision(18, 2);
            b.HasIndex(x => x.TenantId);
        });

        modelBuilder.Entity<ChannelConnection>(b =>
        {
            b.ToTable("channel_connections", "catalog");
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.TenantId);
        });

        modelBuilder.Entity<EbayBusinessProfile>(b =>
        {
            b.ToTable("ebay_business_profiles", "catalog");
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.ChannelConnectionId).IsUnique();
        });

        modelBuilder.Entity<SupplierItem>(b =>
        {
            b.ToTable("supplier_items", "catalog");
            b.HasKey(x => x.Id);
            b.Property(x => x.WholesalePriceGbp).HasPrecision(18, 2);
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasIndex(x => new { x.SupplierConnectionId, x.ExternalVariantId }).IsUnique();
        });

        modelBuilder.Entity<ProductListing>(b =>
        {
            b.ToTable("product_listings", "catalog");
            b.HasKey(x => x.Id);
            b.Property(x => x.CategoryFvfPercent).HasPrecision(5, 2);
            b.Property(x => x.AdRatePercent).HasPrecision(5, 2);
            b.Property(x => x.ReturnsBufferPercent).HasPrecision(5, 2);
            b.Property(x => x.MinMarginPercent).HasPrecision(5, 2);
            b.Property(x => x.TargetPriceGbp).HasPrecision(18, 2);
            b.HasIndex(x => new { x.ChannelConnectionId, x.EbaySku }).IsUnique();
        });

        modelBuilder.Entity<CarrierMapping>(b =>
        {
            b.ToTable("carrier_mappings", "catalog");
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.TenantId, x.SupplierNamePattern }).IsUnique();
        });
    }

    private static void ConfigureOrdersSchema(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EbayOrder>(b =>
        {
            b.ToTable("ebay_orders", "orders");
            b.HasKey(x => x.Id);
            b.Property(x => x.TotalPaidGbp).HasPrecision(18, 2);
            b.HasIndex(x => new { x.ChannelConnectionId, x.EbayOrderId }).IsUnique();
        });

        modelBuilder.Entity<SupplierDispatch>(b =>
        {
            b.ToTable("supplier_dispatches", "orders");
            b.HasKey(x => x.Id);
            b.Property(x => x.ActualCostGbp).HasPrecision(18, 2);
            b.HasIndex(x => x.EbayOrderId);
        });

        modelBuilder.Entity<BuyerMessageLog>(b =>
        {
            b.ToTable("buyer_messages_log", "orders");
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.EbayOrderId);
        });

        modelBuilder.Entity<SyncCursor>(b =>
        {
            b.ToTable("sync_cursors", "orders");
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.ConnectionId, x.SyncType }).IsUnique();
        });
    }

    private static void ConfigureAccountingSchema(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UkTaxProfile>(b =>
        {
            b.ToTable("uk_tax_profiles", "accounting");
            b.HasKey(x => x.Id);
            b.Property(x => x.OtherTaxableIncomeGbp).HasPrecision(18, 2);
            b.Property(x => x.MtdThresholdGbp).HasPrecision(18, 2);
            b.HasIndex(x => new { x.TenantId, x.TaxYear }).IsUnique();
        });

        modelBuilder.Entity<FinancialLedgerEntry>(b =>
        {
            b.ToTable("financial_ledger_entries", "accounting");
            b.HasKey(x => x.Id);
            b.Property(x => x.AmountGbp).HasPrecision(18, 2);
            b.HasIndex(x => new { x.TenantId, x.ExternalTransactionId }).IsUnique();
        });

        modelBuilder.Entity<PayoutBatch>(b =>
        {
            b.ToTable("payout_batches", "accounting");
            b.HasKey(x => x.Id);
            b.Property(x => x.PayoutAmountGbp).HasPrecision(18, 2);
            b.HasIndex(x => new { x.ChannelConnectionId, x.PayoutId }).IsUnique();
        });

        modelBuilder.Entity<OverheadExpense>(b =>
        {
            b.ToTable("overhead_expenses", "accounting");
            b.HasKey(x => x.Id);
            b.Property(x => x.AmountGbp).HasPrecision(18, 2);
            b.HasIndex(x => new { x.TenantId, x.ExpenseDate });
        });

        modelBuilder.Entity<AuditIssue>(b =>
        {
            b.ToTable("audit_issues", "accounting");
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.TenantId, x.Status });
        });

        modelBuilder.Entity<SystemAlert>(b =>
        {
            b.ToTable("system_alerts", "accounting");
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.TenantId, x.IsRead });
        });
    }

    private void ApplyTenantFilters(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TenantMembership>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<SecurityAuditLog>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<SupplierConnection>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<ChannelConnection>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<EbayBusinessProfile>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<SupplierItem>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<ProductListing>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<CarrierMapping>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<EbayOrder>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<SupplierDispatch>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<BuyerMessageLog>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<SyncCursor>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<UkTaxProfile>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<FinancialLedgerEntry>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<PayoutBatch>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<OverheadExpense>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<AuditIssue>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        modelBuilder.Entity<SystemAlert>().HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
    }
}
