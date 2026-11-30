using Digipac.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Digipac.Data;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<DeliveryOrder> DeliveryOrders => Set<DeliveryOrder>();
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();
    public DbSet<SalesPayment> SalesPayments => Set<SalesPayment>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<AuthUser> AuthUsers => Set<AuthUser>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<ErrorLogEntry> ErrorLogs => Set<ErrorLogEntry>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<VehicleHistory> VehicleHistories => Set<VehicleHistory>();
    public DbSet<Load> Loads => Set<Load>();
    public DbSet<LoadOrder> LoadOrders => Set<LoadOrder>();
    public DbSet<PartialDelivery> PartialDeliveries => Set<PartialDelivery>();
    public DbSet<DeliveryEvidence> DeliveryEvidences => Set<DeliveryEvidence>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<PurchaseReceipt> PurchaseReceipts => Set<PurchaseReceipt>();
    public DbSet<PurchaseReceiptLine> PurchaseReceiptLines => Set<PurchaseReceiptLine>();
    public DbSet<SupplierInvoice> SupplierInvoices => Set<SupplierInvoice>();
    public DbSet<SupplierInvoiceReceipt> SupplierInvoiceReceipts => Set<SupplierInvoiceReceipt>();
    public DbSet<SupplierPayment> SupplierPayments => Set<SupplierPayment>();
    public DbSet<SupplierPaymentApplication> SupplierPaymentApplications => Set<SupplierPaymentApplication>();
    public DbSet<TreasuryAccount> TreasuryAccounts => Set<TreasuryAccount>();
    public DbSet<TreasuryMovement> TreasuryMovements => Set<TreasuryMovement>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<TreasuryBankMatch> TreasuryBankMatches => Set<TreasuryBankMatch>();
    public DbSet<CashMovement> CashMovements => Set<CashMovement>();
    public DbSet<CashCount> CashCounts => Set<CashCount>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<TimeClockEntry> TimeClockEntries => Set<TimeClockEntry>();
    public DbSet<QuarantineItem> QuarantineItems => Set<QuarantineItem>();
    public DbSet<SupplierReturn> SupplierReturns => Set<SupplierReturn>();
    public DbSet<SupplierReturnLine> SupplierReturnLines => Set<SupplierReturnLine>();
    public DbSet<SupplierReturnSettlement> SupplierReturnSettlements => Set<SupplierReturnSettlement>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<WarehouseTransfer> WarehouseTransfers => Set<WarehouseTransfer>();
    public DbSet<WarehouseTransferLine> WarehouseTransferLines => Set<WarehouseTransferLine>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<WarehouseStock> WarehouseStocks => Set<WarehouseStock>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<WorkflowNotification> Notifications => Set<WorkflowNotification>();
    public DbSet<PriceList> PriceLists => Set<PriceList>();
    public DbSet<PriceListItem> PriceListItems => Set<PriceListItem>();
    public DbSet<VehiclePosition> VehiclePositions => Set<VehiclePosition>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<CfdiInvoice> CfdiInvoices => Set<CfdiInvoice>();
    public DbSet<AccountReceivable> AccountsReceivable => Set<AccountReceivable>();
    public DbSet<CreditPayment> CreditPayments => Set<CreditPayment>();
    public DbSet<CreditEvaluation> CreditEvaluations => Set<CreditEvaluation>();
    public DbSet<CreditHistoryReview> CreditHistoryReviews => Set<CreditHistoryReview>();
    public DbSet<CashRegisterCut> CashRegisterCuts => Set<CashRegisterCut>();
    public DbSet<AccountingEntry> AccountingEntries => Set<AccountingEntry>();
    public DbSet<AccountingEntryLine> AccountingEntryLines => Set<AccountingEntryLine>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteLine> QuoteLines => Set<QuoteLine>();
    public DbSet<CreditLineRequest> CreditLineRequests => Set<CreditLineRequest>();
    public DbSet<OfficeSupply> OfficeSupplies => Set<OfficeSupply>();
    public DbSet<OfficeSupplyMovement> OfficeSupplyMovements => Set<OfficeSupplyMovement>();
    public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
    public DbSet<SalesReturnLine> SalesReturnLines => Set<SalesReturnLine>();
    public DbSet<BankStatementLine> BankStatementLines => Set<BankStatementLine>();
    public DbSet<BankMatch> BankMatches => Set<BankMatch>();
    public DbSet<AccountingPeriodClose> AccountingPeriodCloses => Set<AccountingPeriodClose>();
    public DbSet<BureauConsent> BureauConsents => Set<BureauConsent>();
    public DbSet<MaterialHold> MaterialHolds => Set<MaterialHold>();
    public DbSet<MaterialHoldEvent> MaterialHoldEvents => Set<MaterialHoldEvent>();
    public DbSet<OfficeSupplyStock> OfficeSupplyStocks => Set<OfficeSupplyStock>();
    public DbSet<InventoryFinding> InventoryFindings => Set<InventoryFinding>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<OfficeSupplyRequest> OfficeSupplyRequests => Set<OfficeSupplyRequest>();
    public DbSet<InventoryAuditOrder> InventoryAuditOrders => Set<InventoryAuditOrder>();
    public DbSet<Consolidation> Consolidations => Set<Consolidation>();
    public DbSet<ConsolidationOrder> ConsolidationOrders => Set<ConsolidationOrder>();
    public DbSet<ExtraordinaryRoute> ExtraordinaryRoutes => Set<ExtraordinaryRoute>();
    public DbSet<LogisticsIncident> LogisticsIncidents => Set<LogisticsIncident>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<DeliveryOrder>(entity =>
        {
            entity.ToTable("DELIVERYORDER");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DeliveryMethod).HasMaxLength(20).IsRequired().HasDefaultValue(DeliveryMethods.Delivery);
            entity.Property(x => x.Customer).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Weight).HasPrecision(12, 2);
            entity.Property(x => x.DeliveryAddress).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Sector).HasMaxLength(100).IsRequired();
            entity.Property(x => x.CreatedAt).IsRequired();
            entity.Property(x => x.ScheduledDate);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(50);
            entity.Property(x => x.IsPriority).IsRequired();
            entity.Property(x => x.PriorityReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.PriorityLevel).IsRequired().HasDefaultValue(3);
            entity.Property(x => x.ExternalFolio).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.DeliveryLatitude).HasPrecision(9, 6).IsRequired(false);
            entity.Property(x => x.DeliveryLongitude).HasPrecision(9, 6).IsRequired(false);

            entity.HasIndex(x => x.ScheduledDate);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.ExternalFolio).IsUnique().HasFilter("[ExternalFolio] IS NOT NULL");
            entity.HasIndex(x => new {x.Sector, x.PriorityLevel, x.ScheduledDate});
            entity.Property(x => x.CustomerPhone).HasMaxLength(20).IsRequired(false);
            entity.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(20).IsRequired(false);
            entity.Property(x => x.PaymentStatus).HasConversion<string>().HasMaxLength(20).IsRequired(false);
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.TaxAmount).HasPrecision(18, 2);
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.Property(x => x.AmountPaid).HasPrecision(18, 2);
            entity.Ignore(x => x.BalanceDue);
            entity.HasIndex(x => x.CustomerPhone);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.SalesWarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.SalesLines).WithOne(x => x.DeliveryOrder).HasForeignKey(x => x.DeliveryOrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Payments).WithOne().HasForeignKey(x => x.DeliveryOrderId).OnDelete(DeleteBehavior.Cascade);
            entity.Property(x => x.AssignedToUserId).HasMaxLength(50).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasIndex(x => new { x.Status, x.StageEnteredAtUtc });
        });

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.ToTable("VEHICLES");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Capacity).HasPrecision(12, 2);
            entity.Property(x => x.Brand).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Model).HasMaxLength(150).IsRequired();
            entity.Property(x => x.LicensePlate).HasMaxLength(50).IsRequired();
            entity.Property(x => x.IsActive).IsRequired();
            entity.Property(x => x.AvailabilityReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.CurrentLoadId).IsRequired(false);
            entity.Property(x => x.UnavailableSinceUtc).IsRequired(false);
            entity.HasIndex(x => new{x.IsActive,x.IsAvailable});
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

            entity.HasIndex(x => x.IsAvailable);
        });

        modelBuilder.Entity<OrderStatusHistory>(entity =>
        {
            entity.ToTable("ORDERSTATUSHISTORIES");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.OrderId).IsRequired();
            entity.Property(x => x.PreviousStatus).HasConversion<string>().HasMaxLength(50);
            entity.Property(x => x.NewStatus).HasConversion<string>().HasMaxLength(50);
            entity.Property(x => x.ChangedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ChangedAt).IsRequired();
            entity.Property(x => x.TicketReference).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();

            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.OrderId);
            entity.HasIndex(x => x.ChangedAt);
        });

        modelBuilder.Entity<VehicleHistory>(entity =>
        {
            entity.ToTable("VEHICLEHISTORY");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.PropertyName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.OldValue).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.NewValue).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.ChangeByUser).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ChangedAt).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(500);

            entity.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).
                OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.VehicleId);
            entity.HasIndex(x => x.ChangedAt);
        });

        modelBuilder.Entity<AuthUser>(entity =>
        {
            entity.ToTable("AUTHUSERS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Username).HasMaxLength(50).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(50).IsRequired();
            entity.Property(x => x.IsActive).IsRequired();
            entity.Property(x => x.CreatedAt).IsRequired();

            entity.HasIndex(x => x.Username).IsUnique();
            entity.Property(x => x.Email).HasMaxLength(200).IsRequired(false);
            entity.HasIndex(x => x.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.SetNull);
            // Los departamentos se desactivan, no se borran; Restrict evita dos rutas de cascada desde ALMACENES.
            entity.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.DepartmentId);
        });

        modelBuilder.Entity<DeliveryOrder>(entity =>
        {
            entity.Property(x => x.DeliveryZone).HasMaxLength(10);
            entity.Property(x => x.DeliverySurcharge).HasPrecision(12, 2);
        });

        modelBuilder.Entity<ErrorLogEntry>(entity =>
        {
            entity.ToTable("ERRORLOGS");
            entity.Property(x => x.Source).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Location).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.ExceptionType).HasMaxLength(200);
            entity.Property(x => x.StackTrace).HasMaxLength(8000);
            entity.Property(x => x.CorrelationId).HasMaxLength(64);
            entity.Property(x => x.AppVersion).HasMaxLength(40).IsRequired();
            entity.Property(x => x.UserId).HasMaxLength(50);
            entity.Property(x => x.Username).HasMaxLength(50);
            entity.Property(x => x.UserAgent).HasMaxLength(300);
            entity.Property(x => x.Url).HasMaxLength(500);
            entity.Property(x => x.Fingerprint).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => new { x.Fingerprint, x.LastOccurredAtUtc });
            entity.HasIndex(x => new { x.Source, x.LastOccurredAtUtc });
        });

        modelBuilder.Entity<AuditEntry>(entity =>
        {
            entity.ToTable("AUDITENTRIES");
            entity.Property(x => x.UserId).HasMaxLength(50);
            entity.Property(x => x.Username).HasMaxLength(50);
            entity.Property(x => x.Role).HasMaxLength(50);
            entity.Property(x => x.Action).HasMaxLength(10).IsRequired();
            entity.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.EntityKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Changes).HasMaxLength(8000);
            entity.Property(x => x.Origin).HasMaxLength(300);
            entity.Property(x => x.CorrelationId).HasMaxLength(64);
            entity.Property(x => x.IpAddress).HasMaxLength(64);
            entity.HasIndex(x => x.AtUtc);
            entity.HasIndex(x => new { x.EntityType, x.EntityKey });
            entity.HasIndex(x => x.UserId);
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.ToTable("PASSWORDRESETTOKENS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.UserId).HasMaxLength(50).IsRequired();
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(x => x.IssuedBy).HasMaxLength(50).IsRequired();
            entity.Property(x => x.RequestedFromIp).HasMaxLength(64).IsRequired(false);
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.UserId, x.UsedAtUtc });
            entity.HasOne<AuthUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Load>(entity =>
        {
            entity.ToTable("LOADS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RouteDate).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(x => x.TotalWeight).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.CreatedAtUtc).IsRequired();
            entity.Property(x => x.PlannedPolyline).HasColumnType("nvarchar(max)").IsRequired(false);
            entity.Property(x => x.RouteMode).HasMaxLength(20).IsRequired();
            entity.Property(x => x.RouteKind).HasMaxLength(20).IsRequired().HasDefaultValue(RouteKinds.Regular);
            entity.Property(x => x.ReturnLatitude).HasPrecision(9, 6).IsRequired(false);
            entity.Property(x => x.ReturnLongitude).HasPrecision(9, 6).IsRequired(false);
            // Migración 015: validación GPS y cierre previo del retorno.
            entity.Property(x => x.ReturnAccuracyMeters).HasPrecision(9, 2).IsRequired(false);
            entity.Property(x => x.ReturnDistanceMeters).HasPrecision(10, 2).IsRequired(false);
            entity.Property(x => x.ReturnGpsStatus).HasMaxLength(30).IsRequired(false);
            entity.Property(x => x.ReturnValidation).HasMaxLength(20).IsRequired(false);
            entity.Property(x => x.ReturnUndeliveredNotes).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.ReturnOverrideByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ReturnOverrideReason).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.DriverUserId).HasMaxLength(50).IsRequired(false);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.ReturnWarehouseId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.OriginWarehouseId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.ActualReturnWarehouseId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.DriverUserId);

            entity.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new {x.VehicleId, x.RouteDate});
        });

        modelBuilder.Entity<LoadOrder>(entity =>
        {
            entity.ToTable("LOADORDERS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.AssignedWeight).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.Sequence).IsRequired();
            entity.HasOne(x => x.Load).WithMany(x => x.Orders).HasForeignKey(x => x.LoadId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            { x.LoadId, x.OrderId }).IsUnique();
        });

        modelBuilder.Entity<PartialDelivery>(entity =>
        {
            entity.ToTable("PARTIALDELIVERIES");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.OrderedWeight).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.DeliveredWeight).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.PendingWeight).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Comments).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.RegisteredByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.RegisteredAtUtc).IsRequired();

            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.OrderId);
        });

        modelBuilder.Entity<DeliveryEvidence>(entity =>
        {
            entity.ToTable("DELIVERYEVIDENCES");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EvidenceType).HasMaxLength(50).IsRequired();
            entity.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.StoredFileName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.FileSize).IsRequired();
            entity.Property(x => x.Comments).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.UploadedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.UploadedAtUtc).IsRequired();
            entity.Property(x => x.Sha256).HasMaxLength(64).IsRequired(false);
            entity.Property(x => x.Latitude).HasPrecision(9, 6).IsRequired(false);
            entity.Property(x => x.Longitude).HasPrecision(9, 6).IsRequired(false);
            entity.Property(x => x.AccuracyMeters).HasPrecision(9, 2).IsRequired(false);
            entity.Property(x => x.OrderStatusAtUpload).HasMaxLength(30).IsRequired(false);
            entity.HasOne<Load>().WithMany().HasForeignKey(x => x.LoadId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Consolidation>().WithMany().HasForeignKey(x => x.ConsolidationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.Sha256);
            entity.HasIndex(x => new { x.OrderId, x.UploadedAtUtc });

            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.OrderId).
            OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.OrderId);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("CUSTOMERS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CustomerCode).HasMaxLength(50).IsRequired();
            entity.Property(x => x.LegalName).HasMaxLength(250).IsRequired();
            entity.Property(x => x.TaxId).HasMaxLength(50).IsRequired(false);
            entity.Property(x => x.ContactName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(200).IsRequired();
            entity.Property(x => x.DefaultDeliveryAddress).HasMaxLength(500).IsRequired();
            entity.Property(x => x.DefaultSector).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.DefaultLatitude).HasPrecision(9, 6).IsRequired(false);
            entity.Property(x => x.DefaultLongitude).HasPrecision(9, 6).IsRequired(false);
            entity.HasIndex(x => x.CustomerCode).IsUnique();
            entity.HasIndex(x => x.LegalName);
        });

        modelBuilder.Entity<DeliveryOrder>().HasOne(x => x.CustomerEntity).WithMany()
            .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.ToTable("SUPPLIERS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SupplierCode).HasMaxLength(50).IsRequired();
            entity.Property(x => x.LegalName).HasMaxLength(250).IsRequired();
            entity.Property(x => x.TaxId).HasMaxLength(50).IsRequired();
            entity.Property(x => x.TradeName).HasMaxLength(250).IsRequired(false);
            entity.Property(x => x.Country).HasMaxLength(2).IsRequired().HasDefaultValue("MX");
            entity.Property(x => x.FiscalRegime).HasMaxLength(10).IsRequired(false);
            entity.Property(x => x.PostalCode).HasMaxLength(10).IsRequired(false);
            entity.Property(x => x.Address).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.DefaultCurrency).HasMaxLength(3).IsRequired().HasDefaultValue(Currencies.Mxn);
            entity.Property(x => x.CreditLimit).HasPrecision(18, 2).HasDefaultValue(0m);
            entity.Property(x => x.CreditDays).HasDefaultValue(0);
            entity.Property(x => x.IsForeign).HasDefaultValue(false);
            entity.Property(x => x.BankName).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.BankAccount).HasMaxLength(34).IsRequired(false);
            entity.Property(x => x.Category).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Notes).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.DeactivationReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.UpdatedByUserId).HasMaxLength(100).IsRequired(false);
            entity.HasIndex(x => x.SupplierCode).IsUnique();
            entity.HasIndex(x => x.TaxId).IsUnique();
        });

        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.ToTable("WAREHOUSES");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.City).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.State).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.PostalCode).HasMaxLength(10).IsRequired(false);
            entity.Property(x => x.Type).HasMaxLength(20).IsRequired().HasDefaultValue(WarehouseTypes.Warehouse);
            entity.Property(x => x.Latitude).HasPrecision(11, 8).IsRequired(false);
            entity.Property(x => x.Longitude).HasPrecision(11, 8).IsRequired(false);
            entity.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<PurchaseOrder>(entity =>
        {
            entity.ToTable("PURCHASEORDERS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Folio).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2).IsRequired();
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ApprovedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Notes).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.RequestFolio).HasMaxLength(50).IsRequired(false);
            entity.Property(x => x.ConvertedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CancelledByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CancellationReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired().HasDefaultValue(Currencies.Mxn);
            entity.Property(x => x.ExchangeRate).HasPrecision(18, 6).HasDefaultValue(1m);
            entity.HasIndex(x => x.Folio).IsUnique();
            entity.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.DestinationWarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.DeliveryOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.DeliveryOrderId);
            entity.HasIndex(x => x.Status);
        });

        modelBuilder.Entity<PurchaseOrderLine>(entity =>
        {
            entity.ToTable("PURCHASEORDERLINES");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.PartNumber).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3).IsRequired();
            entity.Property(x => x.ReceivedQuantity).HasPrecision(18, 3).IsRequired();
            entity.Property(x => x.UnitCost).HasPrecision(18, 2).IsRequired();
            entity.Property(x => x.TotalCost).HasPrecision(18, 2).IsRequired();
            entity.HasOne(x => x.PurchaseOrder).WithMany(x => x.Lines).HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PurchaseReceipt>(entity =>
        {
            entity.ToTable("RECEPCIONESCOMPRA");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.FolioPrefix).HasMaxLength(Digipac.Services.Folios.PrefixMaxLength).IsRequired(false);
            entity.Property(x => x.SupplierDocument).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ExchangeRate).HasPrecision(18, 6);
            entity.Property(x => x.ExchangeRateSource).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.SubtotalMxn).HasPrecision(18, 2);
            entity.Property(x => x.CostVarianceReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.ReceivedByUserId).HasMaxLength(100).IsRequired();
            entity.HasOne(x => x.PurchaseOrder).WithMany(x => x.Receipts).HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.PurchaseOrderId);
            entity.HasIndex(x => new { x.SupplierId, x.ReceivedAtUtc });
            entity.HasIndex(x => new { x.WarehouseId, x.ReceivedAtUtc });
        });

        modelBuilder.Entity<PurchaseReceiptLine>(entity =>
        {
            entity.ToTable("PARTIDASRECEPCION");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.PartNumber).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.DeliveredQuantity).HasPrecision(18, 3);
            entity.Property(x => x.AcceptedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.RejectedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.RejectionReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.OrderedUnitCost).HasPrecision(18, 4);
            entity.Property(x => x.UnitCost).HasPrecision(18, 4);
            entity.Property(x => x.UnitCostMxn).HasPrecision(18, 4);
            entity.Property(x => x.TotalCostMxn).HasPrecision(18, 2);
            entity.Property(x => x.CostVariancePercent).HasPrecision(9, 2);
            entity.Property(x => x.PreviousAverageCost).HasPrecision(18, 4);
            entity.Property(x => x.NewAverageCost).HasPrecision(18, 4);
            entity.HasOne(x => x.PurchaseReceipt).WithMany(x => x.Lines).HasForeignKey(x => x.PurchaseReceiptId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<PurchaseOrderLine>().WithMany().HasForeignKey(x => x.PurchaseOrderLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryMovement>().WithMany().HasForeignKey(x => x.InventoryMovementId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.PurchaseReceiptId);
            entity.HasIndex(x => x.PurchaseOrderLineId);
            entity.HasIndex(x => new { x.MaterialId, x.PurchaseReceiptId });
        });

        modelBuilder.Entity<SupplierInvoice>(entity =>
        {
            entity.ToTable("FACTURASPROVEEDOR");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Ignore(x => x.NetAmount);
            entity.Property(x => x.FolioPrefix).HasMaxLength(Digipac.Services.Folios.PrefixMaxLength).IsRequired(false);
            entity.Property(x => x.CaptureMode).HasConversion<string>().HasMaxLength(10).IsRequired();
            entity.Property(x => x.Uuid).HasMaxLength(36).IsRequired(false);
            entity.Property(x => x.Series).HasMaxLength(25).IsRequired(false);
            entity.Property(x => x.SupplierFolio).HasMaxLength(40).IsRequired();
            entity.Property(x => x.IssuerRfc).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ReceiverRfc).HasMaxLength(20).IsRequired(false);
            entity.Property(x => x.IssueDate).HasColumnType("date");
            entity.Property(x => x.DueDate).HasColumnType("date");
            entity.Property(x => x.PaymentMethodCode).HasMaxLength(3).IsRequired(false);
            entity.Property(x => x.PaymentFormCode).HasMaxLength(2).IsRequired(false);
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ExchangeRate).HasPrecision(18, 6);
            foreach (var amount in new[] { "Subtotal", "Discount", "TaxAmount", "WithheldVat", "WithheldIsr", "Total", "TotalMxn", "Balance",
                         "OrderedAmount", "ReceivedAmount", "ReceivedAmountMxn", "MatchVariance" })
            {
                entity.Property<decimal>(amount).HasPrecision(18, 2);
            }

            entity.Property(x => x.MatchVariancePercent).HasPrecision(9, 2);
            entity.Property(x => x.MatchStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.ManualJustification).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.AuthorizationReason).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.ReviewedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ReviewNotes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(x => x.CancelledByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CancellationReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.XmlContent).IsRequired(false);
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.Uuid).IsUnique().HasFilter("[Uuid] IS NOT NULL AND [Status] <> 'Cancelled' AND [Status] <> 'Rejected'");
            entity.HasIndex(x => new { x.SupplierId, x.Status, x.DueDate });
            entity.HasIndex(x => new { x.WarehouseId, x.Status, x.DueDate });
            entity.HasIndex(x => new { x.SupplierId, x.Series, x.SupplierFolio });
        });

        modelBuilder.Entity<SupplierInvoiceReceipt>(entity =>
        {
            entity.ToTable("FACTURAPROVEEDORRECEPCIONES");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.OrderedAmount).HasPrecision(18, 2);
            entity.Property(x => x.ReceivedAmount).HasPrecision(18, 2);
            entity.Property(x => x.ReceivedAmountMxn).HasPrecision(18, 2);
            entity.HasOne(x => x.SupplierInvoice).WithMany(x => x.Receipts).HasForeignKey(x => x.SupplierInvoiceId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.PurchaseReceipt).WithMany().HasForeignKey(x => x.PurchaseReceiptId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.SupplierInvoiceId);
            entity.HasIndex(x => x.PurchaseReceiptId).IsUnique().HasFilter("[IsActive] = 1").HasDatabaseName("UX_FACTURAPROVEEDORRECEPCIONES_ReceiptActive");
        });

        modelBuilder.Entity<SupplierPayment>(entity =>
        {
            entity.ToTable("PAGOSPROVEEDOR");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.FolioPrefix).HasMaxLength(Digipac.Services.Folios.PrefixMaxLength).IsRequired(false);
            entity.Property(x => x.PaymentDate).HasColumnType("date");
            entity.Property(x => x.Method).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ExchangeRate).HasPrecision(18, 6);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.AmountMxn).HasPrecision(18, 2);
            entity.Property(x => x.Reference).HasMaxLength(60).IsRequired(false);
            entity.Property(x => x.SourceAccount).HasMaxLength(60).IsRequired(false);
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.CancelledByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CancellationReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.TreasuryAccount).WithMany().HasForeignKey(x => x.TreasuryAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.SupplierId, x.PaymentDate });
            entity.HasIndex(x => new { x.WarehouseId, x.PaymentDate });
            entity.HasIndex(x => x.TreasuryAccountId);
        });

        modelBuilder.Entity<TreasuryAccount>(entity =>
        {
            entity.ToTable("CUENTASTESORERIA");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.IsCash);
            entity.Property(x => x.Code).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.BankName).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.BankAccount).HasMaxLength(34).IsRequired(false);
            entity.Property(x => x.LedgerAccountCode).HasMaxLength(20).IsRequired();
            entity.Property(x => x.LedgerAccountName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.FundAmount).HasPrecision(18, 2);
            entity.Property(x => x.Balance).HasPrecision(18, 2);
            entity.Property(x => x.CustodianUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => new { x.Kind, x.WarehouseId });
        });

        modelBuilder.Entity<TreasuryMovement>(entity =>
        {
            entity.ToTable("MOVIMIENTOSTESORERIA");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.FolioPrefix).HasMaxLength(Digipac.Services.Folios.PrefixMaxLength).IsRequired(false);
            entity.Property(x => x.MovementDate).HasColumnType("date");
            entity.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.BalanceAfter).HasPrecision(18, 2);
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.Reference).HasMaxLength(60).IsRequired(false);
            entity.Property(x => x.Description).HasMaxLength(300).IsRequired();
            entity.Property(x => x.CounterpartAccountCode).HasMaxLength(20).IsRequired(false);
            entity.Property(x => x.CounterpartAccountName).HasMaxLength(150).IsRequired(false);
            entity.Property(x => x.SourceType).HasMaxLength(30).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.HasOne(x => x.TreasuryAccount).WithMany().HasForeignKey(x => x.TreasuryAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreasuryMovement>().WithMany().HasForeignKey(x => x.ReversalOfId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.TreasuryAccountId, x.MovementDate, x.Id });
            entity.HasIndex(x => new { x.SourceType, x.SourceId });
            entity.HasIndex(x => x.TransferGroup);
            // Un movimiento se revierte una sola vez.
            entity.HasIndex(x => x.ReversalOfId).IsUnique().HasFilter("[ReversalOfId] IS NOT NULL");
        });

        modelBuilder.Entity<ExpenseCategory>(entity =>
        {
            entity.ToTable("CATEGORIASGASTO");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.LedgerAccountCode).HasMaxLength(20).IsRequired();
            entity.Property(x => x.LedgerAccountName).HasMaxLength(150).IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();
            // Catálogo inicial: todas en 601.84; Contabilidad asigna la subcuenta definitiva de cada categoría.
            entity.HasData(ExpenseCategorySeed.All);
        });

        modelBuilder.Entity<Expense>(entity =>
        {
            entity.ToTable("GASTOS");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.FolioPrefix).HasMaxLength(Digipac.Services.Folios.PrefixMaxLength).IsRequired(false);
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.ExpenseDate).HasColumnType("date");
            entity.Property(x => x.PayeeName).HasMaxLength(250).IsRequired();
            entity.Property(x => x.PayeeRfc).HasMaxLength(20).IsRequired(false);
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ExchangeRate).HasPrecision(18, 6);
            foreach (var amount in new[] { "Subtotal", "TaxAmount", "WithheldVat", "WithheldIsr", "Total", "TotalMxn" })
            {
                entity.Property<decimal>(amount).HasPrecision(18, 2);
            }

            entity.Property(x => x.VoucherKind).HasConversion<string>().HasMaxLength(10).IsRequired();
            entity.Property(x => x.Uuid).HasMaxLength(36).IsRequired(false);
            entity.Property(x => x.XmlContent).IsRequired(false);
            entity.Property(x => x.AttachmentPath).HasMaxLength(300).IsRequired(false);
            entity.Property(x => x.AttachmentFileName).HasMaxLength(255).IsRequired(false);
            entity.Property(x => x.AttachmentContentType).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.AttachmentSha256).HasMaxLength(64).IsRequired(false);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.RequiredApproval).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.SubmittedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ReviewedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ReviewNotes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.PaymentReference).HasMaxLength(60).IsRequired(false);
            entity.Property(x => x.PaidByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.CancelledByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CancellationReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.TreasuryAccount).WithMany().HasForeignKey(x => x.TreasuryAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.Uuid).IsUnique().HasFilter("[Uuid] IS NOT NULL AND [Status] <> 'Cancelled' AND [Status] <> 'Rejected'");
            entity.HasIndex(x => x.AttachmentSha256);
            entity.HasIndex(x => new { x.WarehouseId, x.Status, x.ExpenseDate });
            entity.HasIndex(x => new { x.DepartmentId, x.ExpenseDate });
            entity.HasIndex(x => new { x.Status, x.RequiredApproval });
        });

        modelBuilder.Entity<TreasuryBankMatch>(entity =>
        {
            entity.ToTable("CONCILIACIONESTESORERIA");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.HasOne<BankStatementLine>().WithMany(x => x.TreasuryMatches).HasForeignKey(x => x.BankStatementLineId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.TreasuryMovement).WithMany().HasForeignKey(x => x.TreasuryMovementId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.BankStatementLineId);
            // Un movimiento de tesorería se concilia contra un solo renglón del estado de cuenta.
            entity.HasIndex(x => x.TreasuryMovementId).IsUnique();
        });

        modelBuilder.Entity<SupplierPaymentApplication>(entity =>
        {
            entity.ToTable("APLICACIONESPAGOPROVEEDOR");
            entity.HasKey(x => x.Id);
            foreach (var amount in new[] { "Amount", "PreviousBalance", "NewBalance", "AmountMxnAtInvoiceRate", "AmountMxnAtPaymentRate", "ExchangeDifferenceMxn" })
            {
                entity.Property<decimal>(amount).HasPrecision(18, 2);
            }

            entity.HasOne(x => x.SupplierPayment).WithMany(x => x.Applications).HasForeignKey(x => x.SupplierPaymentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.SupplierInvoice).WithMany(x => x.Applications).HasForeignKey(x => x.SupplierInvoiceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.SupplierPaymentId);
            entity.HasIndex(x => x.SupplierInvoiceId);
        });

        modelBuilder.Entity<WarehouseTransfer>(entity =>
        {
            entity.Property(x => x.ApprovedByUserId).HasMaxLength(100).IsRequired(false);
            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.DeliveryOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.DeliveryOrderId);
            entity.HasIndex(x => x.Status);
        });

        modelBuilder.Entity<WarehouseTransferLine>(entity =>
        {
            entity.Property(x => x.Quantity).HasPrecision(18, 3).IsRequired();
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Material>(entity =>
        {
            entity.ToTable("MATERIALS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.PartNumber).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Barcode).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Group).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Brand).HasMaxLength(150).IsRequired(false);
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.UnitOfMeasure).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(10).IsRequired();
            entity.Property(x => x.UnitCost).HasPrecision(18, 4);
            entity.Property(x => x.SuggestedPrice).HasPrecision(18, 4);
            entity.Property(x => x.TaxRate).HasPrecision(7, 4);
            entity.Property(x => x.SatCode).HasMaxLength(50).IsRequired(false);
            entity.Property(x => x.WeightKg).HasPrecision(18, 4).IsRequired(false);
            entity.Property(x => x.MinimumStock).HasPrecision(18, 3);
            entity.Property(x => x.ReorderPoint).HasPrecision(18, 3);
            entity.Property(x => x.MaximumStock).HasPrecision(18, 3);
            entity.HasIndex(x => x.SourceKey).IsUnique();
            entity.HasIndex(x => x.PartNumber);
            entity.HasIndex(x => new { x.Group, x.IsActive });
            entity.Property(x => x.IsObsolete).HasDefaultValue(false);
            entity.Property(x => x.ObsoletedByUserId).HasMaxLength(50).IsRequired(false);
            entity.Property(x => x.ObsoleteReason).HasMaxLength(300).IsRequired(false);
            entity.HasIndex(x => x.IsObsolete);
        });

        modelBuilder.Entity<WarehouseStock>(entity =>
        {
            entity.ToTable("WAREHOUSESTOCKS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.QuantityOnHand).HasPrecision(18, 3);
            entity.Property(x => x.QuantityReserved).HasPrecision(18, 3);
            entity.Property(x => x.AverageUnitCost).HasPrecision(18, 4);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasIndex(x => new { x.WarehouseId, x.MaterialId }).IsUnique();
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Material).WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InventoryMovement>(entity =>
        {
            entity.ToTable("INVENTORYMOVEMENTS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MovementType).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitCost).HasPrecision(18, 4);
            entity.Property(x => x.PreviousBalance).HasPrecision(18, 3);
            entity.Property(x => x.NewBalance).HasPrecision(18, 3);
            entity.Property(x => x.ReferenceType).HasMaxLength(50).IsRequired(false);
            entity.Property(x => x.ReferenceId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.UserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.WarehouseId, x.MaterialId, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.ReferenceType, x.ReferenceId });
        });

        modelBuilder.Entity<WorkflowNotification>(entity =>
        {
            entity.ToTable("WORKFLOWNOTIFICATIONS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RecipientUserId).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Module).HasMaxLength(50).IsRequired();
            entity.Property(x => x.EntityType).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Link).HasMaxLength(300).IsRequired(false);
            entity.Property(x => x.Department).HasMaxLength(50).IsRequired(false);
            entity.HasOne<AuthUser>().WithMany().HasForeignKey(x => x.RecipientUserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.RecipientUserId, x.IsRead, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.EntityType, x.EntityId, x.IsCompleted });
        });

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.Property(x => x.GpsDeviceId).HasMaxLength(100).IsRequired(false);
            entity.HasIndex(x => x.GpsDeviceId).IsUnique().HasFilter("[GpsDeviceId] IS NOT NULL");
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PriceList>(entity =>
        {
            entity.ToTable("PRICELISTS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.Currency).HasMaxLength(10).IsRequired();
            entity.Property(x => x.SeasonName).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ValidFrom).HasColumnType("date").IsRequired(false);
            entity.Property(x => x.ValidTo).HasColumnType("date").IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => new { x.IsActive, x.ValidFrom, x.ValidTo });
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PriceListItem>(entity =>
        {
            entity.ToTable("PRICELISTITEMS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 4);
            entity.Property(x => x.MinQuantity).HasPrecision(18, 3);
            entity.HasOne(x => x.PriceList).WithMany(x => x.Items).HasForeignKey(x => x.PriceListId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.PriceListId, x.MaterialId, x.MinQuantity }).IsUnique();
            entity.HasIndex(x => x.MaterialId);
        });

        modelBuilder.Entity<VehiclePosition>(entity =>
        {
            entity.ToTable("VEHICLEPOSITIONS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Latitude).HasPrecision(9, 6);
            entity.Property(x => x.Longitude).HasPrecision(9, 6);
            entity.Property(x => x.SpeedKmh).HasPrecision(6, 2);
            entity.Property(x => x.HeadingDegrees).HasPrecision(5, 2);
            entity.Property(x => x.AccuracyMeters).HasPrecision(8, 2);
            entity.Property(x => x.Source).HasMaxLength(30).IsRequired();
            entity.Property(x => x.DeviceId).HasMaxLength(100).IsRequired(false);
            entity.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.VehicleId, x.RecordedAtUtc });
            entity.HasIndex(x => x.LoadId);
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("TICKETS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TicketCode).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(4000).IsRequired();
            // Enums como entero.
            entity.Property(x => x.Priority).HasConversion<int>().IsRequired();
            entity.Property(x => x.Status).HasConversion<int>().IsRequired();
            entity.Property(x => x.Category).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ReportedByUserId).HasMaxLength(50).IsRequired(false);
            entity.Property(x => x.AssignedToUserId).HasMaxLength(50).IsRequired(false);
            entity.Property(x => x.ResolutionNotes).HasMaxLength(2000).IsRequired(false);
            entity.Property(x => x.Source).HasConversion<int>().HasDefaultValue(TicketSource.Manual).HasSentinel((TicketSource)0).IsRequired();
            entity.Property(x => x.CorrelationId).HasMaxLength(64).IsRequired(false);
            entity.Property(x => x.TraceId).HasMaxLength(128).IsRequired(false);
            entity.Property(x => x.ErrorPath).HasMaxLength(300).IsRequired(false);
            entity.Property(x => x.ExceptionType).HasMaxLength(200).IsRequired(false);
            entity.Property(x => x.ErrorFingerprint).HasMaxLength(64).IsRequired(false);
            entity.Property(x => x.OccurrenceCount).HasDefaultValue(1).HasSentinel(0).IsRequired();
            entity.HasIndex(x => x.CorrelationId);
            entity.HasIndex(x => new { x.ErrorFingerprint, x.Status });
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasIndex(x => x.TicketCode).IsUnique();
            entity.HasIndex(x => new { x.Status, x.Priority });
            entity.HasIndex(x => x.AssignedToUserId);
            entity.HasIndex(x => x.ReportedByUserId);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AuthUser>().WithMany().HasForeignKey(x => x.ReportedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AuthUser>().WithMany().HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SalesOrderLine>(entity =>
        {
            entity.ToTable("SALESORDERLINES");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.UnitOfMeasure).HasMaxLength(50).IsRequired();
            entity.Property(x => x.FulfillmentAction).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 4);
            entity.Property(x => x.TaxRate).HasPrecision(7, 4);
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.TaxAmount).HasPrecision(18, 2);
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.SoldAtUtc);
            entity.HasIndex(x => new { x.MaterialId, x.SoldAtUtc });
            entity.HasIndex(x => new { x.WarehouseId, x.SoldAtUtc });
        });

        modelBuilder.Entity<SalesPayment>(entity =>
        {
            entity.ToTable("SALESPAYMENTS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Instrument).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.AmountTendered).HasPrecision(18, 2);
            entity.Property(x => x.ChangeGiven).HasPrecision(18, 2);
            entity.Property(x => x.Reference).HasMaxLength(60).IsRequired(false);
            entity.Property(x => x.ReceivedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.HasIndex(x => x.DeliveryOrderId);
        });

        ConfigureAccounting(modelBuilder);
        ConfigureCommercial(modelBuilder);
        ConfigureOperations(modelBuilder);
        ConfigureTraceability(modelBuilder);
        ConfigureHolds(modelBuilder);
        ConfigureTransfers(modelBuilder);
        ConfigureDepartments(modelBuilder);
        ConfigureAudits(modelBuilder);
        ConfigureTimeClock(modelBuilder);

        ApplyUtcDateTimeConvention(modelBuilder);
    }

    /// <summary>Sesiones (renovación y cierre del token) y reloj checador (tiempo activo vs inactivo). Script 021.</summary>
    private static void ConfigureTimeClock(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.ToTable("SESIONESUSUARIO");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.UserId).HasMaxLength(50).IsRequired();
            entity.Property(x => x.EndReason).HasMaxLength(20).IsRequired(false);
            entity.Property(x => x.IpAddress).HasMaxLength(64).IsRequired(false);
            entity.Property(x => x.UserAgent).HasMaxLength(256).IsRequired(false);
            entity.HasOne<AuthUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.UserId, x.EndedAtUtc });
        });

        modelBuilder.Entity<TimeClockEntry>(entity =>
        {
            entity.ToTable("RELOJCHECADOR");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.UserId).HasMaxLength(50).IsRequired();
            entity.Property(x => x.BusinessDate).HasColumnType("date");
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(12).IsRequired();
            entity.Property(x => x.CloseReason).HasMaxLength(20).IsRequired(false);
            // Restrict: el historial de asistencia no se borra en cascada (usuarios y sucursales se desactivan, no se eliminan).
            entity.HasOne<AuthUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            // Un solo periodo abierto por usuario (varias pestañas o equipos comparten el mismo).
            entity.HasIndex(x => x.UserId).IsUnique().HasFilter("[Status] = N'Open'").HasDatabaseName("UX_RELOJCHECADOR_UserOpen");
            entity.HasIndex(x => new { x.BusinessDate, x.WarehouseId });
            entity.HasIndex(x => new { x.UserId, x.BusinessDate });
        });
    }

    /// <summary>Sella prefijo de almacén y folio de documento en los movimientos nuevos (y prefijo en almacenes nuevos).</summary>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        MaterialHoldSynchronizer.SyncAsync(this, CancellationToken.None).GetAwaiter().GetResult();
        ConsolidationSynchronizer.SyncAsync(this, CancellationToken.None).GetAwaiter().GetResult();
        TraceabilityStamper.StampAsync(this, CancellationToken.None).GetAwaiter().GetResult();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        await MaterialHoldSynchronizer.SyncAsync(this, cancellationToken);
        await ConsolidationSynchronizer.SyncAsync(this, cancellationToken);
        await TraceabilityStamper.StampAsync(this, cancellationToken);
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Migración 011: órdenes de auditoría/conteo con partidas (existencia congelada, conteo y texto del hallazgo).</summary>
    private static void ConfigureAudits(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryAuditOrder>(entity =>
        {
            entity.ToTable("ORDENESAUDITORIA");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.Type).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(150).IsRequired();
            entity.Property(x => x.MaterialGroup).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.AuditorUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.StartedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.SubmittedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ClosedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ClosingNotes).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.CancellationReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.InventoryAuditOrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.WarehouseId, x.Status });
            entity.HasIndex(x => new { x.Status, x.ScheduledDate });
        });

        modelBuilder.Entity<InventoryAuditLine>(entity =>
        {
            entity.ToTable("PARTIDASAUDITORIA");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Difference);
            entity.Property(x => x.ItemKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(300).IsRequired();
            entity.Property(x => x.UnitOfMeasure).HasMaxLength(30).IsRequired();
            entity.Property(x => x.SystemQuantity).HasPrecision(18, 3);
            entity.Property(x => x.CountedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.AdjustedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.CountedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.FindingText).HasMaxLength(1000).IsRequired(false);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OfficeSupply>().WithMany().HasForeignKey(x => x.OfficeSupplyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryFinding>().WithMany().HasForeignKey(x => x.FindingId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    /// <summary>Migración 010: departamentos con encargado, existencia de insumos por departamento y solicitudes de resurtimiento.</summary>
    private static void ConfigureDepartments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>(entity =>
        {
            entity.ToTable("DEPARTAMENTOS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.ManagerUserId).HasMaxLength(100).IsRequired(false);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.WarehouseId, x.Code }).IsUnique();
            entity.HasIndex(x => x.ManagerUserId);
        });

        modelBuilder.Entity<OfficeSupplyStock>(entity =>
        {
            entity.Property(x => x.ReorderPoint).HasPrecision(18, 3).HasDefaultValue(0m);
            entity.Property(x => x.TargetQuantity).HasPrecision(18, 3).HasDefaultValue(0m);
            entity.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.OfficeSupplyId, x.WarehouseId, x.DepartmentId }).IsUnique().HasFilter("[DepartmentId] IS NOT NULL");
        });

        modelBuilder.Entity<OfficeSupplyMovement>(entity =>
        {
            entity.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.DepartmentId, x.CreatedAtUtc });
        });

        modelBuilder.Entity<OfficeSupplyRequest>(entity =>
        {
            entity.ToTable("SOLICITUDESINSUMOS");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Source).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.RequestedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.DecidedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.DecisionNotes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.OfficeSupplyRequestId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.DepartmentId, x.Status });
            entity.HasIndex(x => new { x.WarehouseId, x.Status });
        });

        modelBuilder.Entity<OfficeSupplyRequestLine>(entity =>
        {
            entity.ToTable("PARTIDASSOLICITUDINSUMOS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.FulfilledQuantity).HasPrecision(18, 3);
            entity.HasOne<OfficeSupply>().WithMany().HasForeignKey(x => x.OfficeSupplyId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    /// <summary>Migración 009: traspasos con salida en tránsito y entrada confirmada, insumos por almacén y hallazgos.</summary>
    private static void ConfigureTransfers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WarehouseTransfer>(entity =>
        {
            entity.Property(x => x.Kind).HasMaxLength(20).IsRequired().HasDefaultValue(WarehouseTransferKinds.Inventory);
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.ShippedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CancelledByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CancellationReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.HasDiscrepancies).HasDefaultValue(false);
            entity.HasIndex(x => new { x.DestinationWarehouseId, x.Status });
            entity.HasIndex(x => new { x.SourceWarehouseId, x.Status });
        });

        modelBuilder.Entity<WarehouseTransferLine>(entity =>
        {
            entity.Property(x => x.ShippedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.ReceivedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitCost).HasPrecision(18, 4);
            entity.Property(x => x.DiscrepancyNotes).HasMaxLength(500).IsRequired(false);
            entity.HasOne<OfficeSupply>().WithMany().HasForeignKey(x => x.OfficeSupplyId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WarehouseStock>(entity => entity.Property(x => x.QuantityInTransit).HasPrecision(18, 3).HasDefaultValue(0m));

        modelBuilder.Entity<OfficeSupplyStock>(entity =>
        {
            entity.ToTable("EXISTENCIASINSUMOS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.QuantityInTransit).HasPrecision(18, 3);
            entity.Property(x => x.MinimumQuantity).HasPrecision(18, 3);
            entity.Property(x => x.Location).HasMaxLength(150).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne(x => x.OfficeSupply).WithMany().HasForeignKey(x => x.OfficeSupplyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.OfficeSupplyId, x.WarehouseId }).IsUnique().HasFilter("[DepartmentId] IS NULL");
            entity.HasIndex(x => x.WarehouseId);
        });

        modelBuilder.Entity<OfficeSupplyMovement>(entity =>
        {
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.WarehouseId, x.CreatedAtUtc });
            entity.HasIndex(x => x.WarehouseTransferId);
        });

        modelBuilder.Entity<InventoryFinding>(entity =>
        {
            entity.ToTable("HALLAZGOS");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.Scope).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Source).HasMaxLength(20).IsRequired();
            entity.Property(x => x.SourceFolio).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ExpectedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.ActualQuantity).HasPrecision(18, 3);
            entity.Property(x => x.Difference).HasPrecision(18, 3);
            entity.Property(x => x.Severity).HasMaxLength(10).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.AssignedUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ResolvedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ResolutionNotes).HasMaxLength(2000).IsRequired(false);
            entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OfficeSupply>().WithMany().HasForeignKey(x => x.OfficeSupplyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.WarehouseId, x.Status });
            entity.HasIndex(x => new { x.Source, x.SourceId });
        });
    }

    /// <summary>Migración 008: apartado físico de material (APARTADOS) y su historial.</summary>
    private static void ConfigureHolds(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Consolidation>(entity =>
        {
            entity.ToTable("CONSOLIDADOS");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.RouteDate).HasColumnType("date");
            entity.Property(x => x.Zone).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(20).IsRequired();
            entity.Property(x => x.StopKey).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Customer).HasMaxLength(200).IsRequired();
            entity.Property(x => x.DeliveryAddress).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Latitude).HasPrecision(9, 6).IsRequired(false);
            entity.Property(x => x.Longitude).HasPrecision(9, 6).IsRequired(false);
            entity.Property(x => x.TotalWeight).HasPrecision(18, 2);
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.CancelledByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CancellationReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Load).WithMany().HasForeignKey(x => x.LoadId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Orders).WithOne().HasForeignKey(x => x.ConsolidationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.RouteDate, x.Status });
            entity.HasIndex(x => x.LoadId);
        });

        // Migración 014: incidencias de logística (entrega sin evidencia autorizada; la Etapa 4 suma retornos).
        modelBuilder.Entity<LogisticsIncident>(entity =>
        {
            entity.ToTable("INCIDENCIASLOGISTICA");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.Type).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.RaisedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ResolvedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ResolutionNotes).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Load>().WithMany().HasForeignKey(x => x.LoadId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.Status, x.RaisedAtUtc });
            entity.HasIndex(x => new { x.OrderId, x.Type });
            entity.HasIndex(x => x.LoadId);
        });

        // Migración 013: rutas extraordinarias y urgentes (una por carga).
        modelBuilder.Entity<ExtraordinaryRoute>(entity =>
        {
            entity.ToTable("RUTASEXTRAORDINARIAS");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.Kind).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Justification).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.RequestedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ApprovalStatus).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ApprovalDueDate).HasColumnType("date");
            entity.Property(x => x.DecidedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.DecisionNotes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.EstimatedKm).HasPrecision(9, 2).IsRequired(false);
            entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne(x => x.Load).WithMany().HasForeignKey(x => x.LoadId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.LoadId).IsUnique();
            entity.HasIndex(x => new { x.ApprovalStatus, x.ApprovalDueDate });
            entity.HasIndex(x => x.RequestedAtUtc);
        });

        modelBuilder.Entity<ConsolidationOrder>(entity =>
        {
            entity.ToTable("CONSOLIDADOSPEDIDOS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.AddedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.RemovedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.RemovalReason).HasMaxLength(500).IsRequired(false);
            entity.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            // Un pedido solo puede estar en un consolidado vigente a la vez; los retirados quedan como historial.
            entity.HasIndex(x => x.OrderId).IsUnique().HasFilter("[RemovedAtUtc] IS NULL").HasDatabaseName("UX_CONSOLIDADOSPEDIDOS_Pedido_Vigente");
            entity.HasIndex(x => x.ConsolidationId);
        });

        modelBuilder.Entity<MaterialHold>(entity =>
        {
            entity.ToTable("APARTADOS");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Ignore(x => x.IsOpen);
            entity.Property(x => x.Source).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.CountedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(x => x.Location).HasMaxLength(150).IsRequired(false);
            entity.Property(x => x.ResponsibleUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.DocumentFolio).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.DeliveryOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.WarehouseTransfer).WithMany().HasForeignKey(x => x.WarehouseTransferId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Events).WithOne().HasForeignKey(x => x.MaterialHoldId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.WarehouseId, x.Status });
            entity.HasIndex(x => new { x.DeliveryOrderId, x.WarehouseId, x.MaterialId });
            entity.HasIndex(x => x.DocumentFolio);
        });

        modelBuilder.Entity<MaterialHoldEvent>(entity =>
        {
            entity.ToTable("APARTADOSHISTORIAL");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(30).IsRequired(false);
            entity.Property(x => x.ToStatus).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.Location).HasMaxLength(150).IsRequired(false);
            entity.Property(x => x.UserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.HasIndex(x => new { x.MaterialHoldId, x.CreatedAtUtc });
        });
    }

    /// <summary>Migración 007: prefijo de folio por almacén y trazabilidad de documentos (auditoría).</summary>
    private static void ConfigureTraceability(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false);
            entity.HasIndex(x => x.FolioPrefix).IsUnique().HasFilter("[FolioPrefix] IS NOT NULL");
        });

        modelBuilder.Entity<InventoryMovement>(entity =>
        {
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.WarehousePrefix).HasMaxLength(5).IsRequired(false);
            entity.Property(x => x.DocumentFolio).HasMaxLength(100).IsRequired(false);
            entity.HasIndex(x => x.DocumentFolio);
        });

        modelBuilder.Entity<Quote>(entity => entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false));
        modelBuilder.Entity<SalesReturn>(entity => entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false));
        modelBuilder.Entity<Load>(entity =>
        {
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.FolioPrefix).HasMaxLength(5).IsRequired(false);
        });
    }

    /// <summary>Sucursales, idempotencia de timbrado, devoluciones, conciliación bancaria, cierres y autorizaciones de buró.</summary>
    private static void ConfigureOperations(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.Property(x => x.InvoiceSerie).HasMaxLength(25).IsRequired(false);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.MainWarehouseId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DeliveryOrder>(entity =>
        {
            entity.Property(x => x.ReturnedAmount).HasPrecision(18, 2).HasDefaultValue(0m);
            entity.Property(x => x.RefundedAmount).HasPrecision(18, 2).HasDefaultValue(0m);
        });

        modelBuilder.Entity<SalesPayment>(entity => entity.Property(x => x.IsRefund).HasDefaultValue(false));

        modelBuilder.Entity<CfdiInvoice>(entity =>
        {
            entity.Property(x => x.IdempotencyKey).HasMaxLength(64).IsRequired(false);
            entity.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
            entity.HasIndex(x => x.SalesReturnId);
        });

        modelBuilder.Entity<SalesReturn>(entity =>
        {
            entity.ToTable("DEVOLUCIONESVENTA");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ReasonCode).HasMaxLength(30).IsRequired(false);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.RefundMethod).HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            entity.Property(x => x.RefundReference).HasMaxLength(60).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            foreach (var name in new[] { nameof(SalesReturn.Subtotal), nameof(SalesReturn.TaxAmount), nameof(SalesReturn.IepsAmount), nameof(SalesReturn.Total),
                         nameof(SalesReturn.AppliedToReceivable), nameof(SalesReturn.RefundAmount) })
            {
                entity.Property<decimal>(name).HasPrecision(18, 2);
            }

            entity.Property(x => x.RowVersion).IsRowVersion();
            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.DeliveryOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.RefundPayment).WithMany().HasForeignKey(x => x.RefundPaymentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CreditNoteInvoice).WithMany().HasForeignKey(x => x.CreditNoteInvoiceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.SalesReturnId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.DeliveryOrderId);
            entity.HasIndex(x => x.CreatedAtUtc);
        });

        modelBuilder.Entity<SalesReturnLine>(entity =>
        {
            entity.ToTable("PARTIDASDEVOLUCION");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Condition).HasConversion<string>().HasMaxLength(10).HasDefaultValue(ReturnCondition.Good);
            entity.Property(x => x.QuarantinedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.SourceKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.UnitOfMeasure).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.RestockedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.ReleasedQuantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 4);
            entity.Property(x => x.TaxRate).HasPrecision(5, 2);
            entity.Property(x => x.IepsRate).HasPrecision(5, 2);
            foreach (var name in new[] { nameof(SalesReturnLine.Subtotal), nameof(SalesReturnLine.TaxAmount), nameof(SalesReturnLine.IepsAmount), nameof(SalesReturnLine.Total) })
            {
                entity.Property<decimal>(name).HasPrecision(18, 2);
            }

            entity.HasOne<SalesOrderLine>().WithMany().HasForeignKey(x => x.SalesOrderLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.SalesOrderLineId);
        });

        modelBuilder.Entity<BankStatementLine>(entity =>
        {
            entity.ToTable("MOVIMIENTOSBANCARIOS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.BankAccount).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Reference).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.Difference).HasPrecision(18, 2);
            entity.Property(x => x.Fingerprint).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.ImportedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.MatchedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion();
            entity.HasMany(x => x.Matches).WithOne().HasForeignKey(x => x.BankStatementLineId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => x.Fingerprint).IsUnique();
            entity.HasIndex(x => new { x.PostedDate, x.Status });
        });

        modelBuilder.Entity<BankMatch>(entity =>
        {
            entity.ToTable("CONCILIACIONES");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.HasOne(x => x.SalesPayment).WithMany().HasForeignKey(x => x.SalesPaymentId).OnDelete(DeleteBehavior.Restrict);
            // Un cobro no puede conciliarse contra dos depósitos.
            entity.HasIndex(x => x.SalesPaymentId).IsUnique();
        });

        modelBuilder.Entity<AccountingPeriodClose>(entity =>
        {
            entity.ToTable("CIERRESPERIODO");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ClosedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ReconciledAmount).HasPrecision(18, 2);
            entity.Property(x => x.BankDifferences).HasPrecision(18, 2);
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.HasIndex(x => new { x.Year, x.Month }).IsUnique();
        });

        modelBuilder.Entity<BureauConsent>(entity =>
        {
            entity.ToTable("AUTORIZACIONESBURO");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Channel).HasMaxLength(20).IsRequired();
            entity.Property(x => x.CapturedByUserId).HasMaxLength(100).IsRequired();
            entity.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.CustomerId, x.GrantedAtUtc });
        });
    }

    /// <summary>Cotizaciones, clasificación de clientes, solicitudes de línea de crédito e insumos de oficina.</summary>
    private static void ConfigureCommercial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.Property(x => x.FrequencyOverrideReason).HasMaxLength(300).IsRequired(false);
        });

        modelBuilder.Entity<PriceList>(entity => entity.Property(x => x.FrequentCustomersOnly).HasDefaultValue(false));

        modelBuilder.Entity<SalesPayment>(entity => entity.Property(x => x.MaskedCardNumber).HasMaxLength(19).IsRequired(false));

        modelBuilder.Entity<Quote>(entity =>
        {
            entity.ToTable("COTIZACIONES");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.CustomerName).HasMaxLength(250).IsRequired();
            entity.Property(x => x.CustomerPhone).HasMaxLength(20).IsRequired(false);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Notes).HasMaxLength(1000).IsRequired(false);
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            entity.Property(x => x.TaxAmount).HasPrecision(18, 2);
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.ConvertedOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.QuoteId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.Status, x.ValidUntil });
            entity.HasIndex(x => x.CustomerId);
        });

        modelBuilder.Entity<QuoteLine>(entity =>
        {
            entity.ToTable("PARTIDASCOTIZACION");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.UnitOfMeasure).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 4);
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            entity.Property(x => x.TaxRate).HasPrecision(7, 4);
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.TaxAmount).HasPrecision(18, 2);
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CreditLineRequest>(entity =>
        {
            entity.ToTable("SOLICITUDESLINEACREDITO");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SuggestedLimit).HasPrecision(18, 2);
            entity.Property(x => x.RequestedLimit).HasPrecision(18, 2);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.RequestedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ReviewedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.ReviewNotes).HasMaxLength(500).IsRequired(false);
            entity.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.Status, x.RequestedAtUtc });
            entity.HasIndex(x => x.CustomerId);
        });

        modelBuilder.Entity<OfficeSupply>(entity =>
        {
            entity.ToTable("INSUMOSOFICINA");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Code).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Category).HasMaxLength(80).IsRequired();
            entity.Property(x => x.UnitOfMeasure).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.MinimumQuantity).HasPrecision(18, 3);
            entity.Property(x => x.Location).HasMaxLength(150).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<OfficeSupplyMovement>(entity =>
        {
            entity.ToTable("MOVIMIENTOSINSUMOS");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Type).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.Balance).HasPrecision(18, 3);
            entity.Property(x => x.Area).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Notes).HasMaxLength(300).IsRequired(false);
            entity.Property(x => x.UserId).HasMaxLength(100).IsRequired();
            entity.HasOne<OfficeSupply>().WithMany().HasForeignKey(x => x.OfficeSupplyId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.OfficeSupplyId, x.CreatedAtUtc });
        });
    }

    /// <summary>Contabilidad, facturación CFDI 4.0, cuentas por cobrar, crédito y corte de caja.</summary>
    private static void ConfigureAccounting(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.Property(x => x.FiscalRegime).HasMaxLength(3).IsRequired(false);
            entity.Property(x => x.CfdiUse).HasMaxLength(4).IsRequired(false);
            entity.Property(x => x.FiscalPostalCode).HasMaxLength(5).IsRequired(false);
            entity.Property(x => x.IsCreditCandidate).HasDefaultValue(false);
            entity.Property(x => x.CreditLimit).HasPrecision(18, 2).IsRequired(false);
            entity.Property(x => x.CreditDays).HasDefaultValue(30);
            entity.Property(x => x.DeclaredMonthlyIncome).HasPrecision(18, 2).IsRequired(false);
        });

        modelBuilder.Entity<Material>(entity => entity.Property(x => x.IepsRate).HasPrecision(7, 4).HasDefaultValue(0m));

        modelBuilder.Entity<SalesOrderLine>(entity =>
        {
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2).HasDefaultValue(0m);
            entity.Property(x => x.IepsRate).HasPrecision(7, 4).HasDefaultValue(0m);
            entity.Property(x => x.IepsAmount).HasPrecision(18, 2).HasDefaultValue(0m);
        });

        modelBuilder.Entity<DeliveryOrder>(entity =>
        {
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2).HasDefaultValue(0m);
            entity.Property(x => x.IepsAmount).HasPrecision(18, 2).HasDefaultValue(0m);
        });

        modelBuilder.Entity<SalesPayment>(entity =>
        {
            entity.HasOne(x => x.CashRegisterCut).WithMany().HasForeignKey(x => x.CashRegisterCutId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.CashRegisterCutId);
            entity.HasIndex(x => x.ReceivedAtUtc);
        });

        modelBuilder.Entity<CfdiInvoice>(entity =>
        {
            entity.ToTable("FACTURASCFDI");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.ErrorKind).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Serie).HasMaxLength(25).IsRequired();
            entity.Property(x => x.PaymentMethodCode).HasMaxLength(3).IsRequired(false);
            entity.Property(x => x.PaymentFormCode).HasMaxLength(2).IsRequired(false);
            entity.Property(x => x.IssuerRfc).HasMaxLength(13).IsRequired();
            entity.Property(x => x.IssuerName).HasMaxLength(300).IsRequired();
            entity.Property(x => x.IssuerFiscalRegime).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ExpeditionPostalCode).HasMaxLength(5).IsRequired();
            entity.Property(x => x.ReceiverRfc).HasMaxLength(13).IsRequired();
            entity.Property(x => x.ReceiverName).HasMaxLength(300).IsRequired();
            entity.Property(x => x.ReceiverFiscalRegime).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ReceiverPostalCode).HasMaxLength(5).IsRequired();
            entity.Property(x => x.CfdiUse).HasMaxLength(4).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.Discount).HasPrecision(18, 2);
            entity.Property(x => x.IvaAmount).HasPrecision(18, 2);
            entity.Property(x => x.IepsAmount).HasPrecision(18, 2);
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.Property(x => x.Uuid).HasMaxLength(36).IsRequired(false);
            entity.Property(x => x.SatCertificateNumber).HasMaxLength(20).IsRequired(false);
            entity.Property(x => x.PacProvider).HasMaxLength(60).IsRequired(false);
            entity.Property(x => x.LastError).HasMaxLength(2000).IsRequired(false);
            entity.Property(x => x.Xml).IsRequired(false);
            entity.Property(x => x.CancellationReason).HasMaxLength(2).IsRequired(false);
            entity.Property(x => x.CancelledByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.DeliveryOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.AccountReceivable).WithMany().HasForeignKey(x => x.AccountReceivableId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.RelatedInvoice).WithMany().HasForeignKey(x => x.RelatedInvoiceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CreditPayment).WithMany().HasForeignKey(x => x.CreditPaymentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.Uuid).IsUnique().HasFilter("[Uuid] IS NOT NULL");
            entity.HasIndex(x => new { x.Status, x.Type });
            entity.HasIndex(x => x.DeliveryOrderId);
            entity.HasIndex(x => x.AccountReceivableId);
            entity.HasIndex(x => x.CreditPaymentId);
            entity.HasIndex(x => x.CreatedAtUtc);
        });

        modelBuilder.Entity<AccountReceivable>(entity =>
        {
            entity.ToTable("CUENTASPORCOBRAR");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CustomerName).HasMaxLength(300).IsRequired();
            entity.Property(x => x.CustomerRfc).HasMaxLength(13).IsRequired(false);
            entity.Property(x => x.OriginalAmount).HasPrecision(18, 2);
            entity.Property(x => x.Balance).HasPrecision(18, 2);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.DeliveryOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CreditEvaluation>().WithMany().HasForeignKey(x => x.CreditEvaluationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Payments).WithOne(x => x.AccountReceivable).HasForeignKey(x => x.AccountReceivableId).OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.DeliveryOrderId).IsUnique();
            entity.HasIndex(x => x.CustomerId);
            entity.HasIndex(x => new { x.Status, x.DueDate });
        });

        modelBuilder.Entity<CreditPayment>(entity =>
        {
            entity.ToTable("ABONOSCREDITO");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.PreviousBalance).HasPrecision(18, 2);
            entity.Property(x => x.NewBalance).HasPrecision(18, 2);
            entity.Property(x => x.Instrument).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.PaymentFormCode).HasMaxLength(2).IsRequired();
            entity.Property(x => x.Reference).HasMaxLength(60).IsRequired(false);
            entity.Property(x => x.ReceivedByUserId).HasMaxLength(100).IsRequired();

            entity.HasOne(x => x.SalesPayment).WithMany().HasForeignKey(x => x.SalesPaymentId).OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.SalesPaymentId).IsUnique().HasFilter("[SalesPaymentId] IS NOT NULL");
            entity.HasIndex(x => x.PaidAtUtc);
        });

        modelBuilder.Entity<CreditEvaluation>(entity =>
        {
            entity.ToTable("EVALUACIONCREDITICIA");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RequestedAmount).HasPrecision(18, 2);
            entity.Property(x => x.DeclaredMonthlyIncome).HasPrecision(18, 2);
            entity.Property(x => x.ExternalDebt).HasPrecision(18, 2);
            entity.Property(x => x.CurrentOpenBalance).HasPrecision(18, 2);
            entity.Property(x => x.PaymentCapacity).HasPrecision(18, 2);
            entity.Property(x => x.MaxApprovedAmount).HasPrecision(18, 2);
            entity.Property(x => x.Decision).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.BureauProvider).HasMaxLength(60).IsRequired();
            entity.Property(x => x.BureauReference).HasMaxLength(60).IsRequired();
            entity.Property(x => x.Reasons).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.EvaluatedByUserId).HasMaxLength(100).IsRequired();

            entity.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.CustomerId, x.EvaluatedAtUtc });
            entity.HasOne<CreditHistoryReview>().WithMany().HasForeignKey(x => x.CreditHistoryReviewId).OnDelete(DeleteBehavior.Restrict);
        });

        // Debe coincidir con Database/006_AddCreditHistoryReviews.sql (migración 20261123120000_AddCreditHistoryReviews).
        modelBuilder.Entity<CreditHistoryReview>(entity =>
        {
            entity.ToTable("HISTORIALESCREDITICIOS", table =>
            {
                table.HasCheckConstraint("CK_HISTORIALESCREDITICIOS_Score", "[Score] IS NULL OR [Score] BETWEEN 300 AND 850");
                table.HasCheckConstraint("CK_HISTORIALESCREDITICIOS_ExternalMonthlyDebt", "[ExternalMonthlyDebt] >= 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DocumentType).HasConversion<string>().HasMaxLength(40);
            entity.Property(x => x.DocumentReference).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ReportDate).HasColumnType("date");
            entity.Property(x => x.ExternalMonthlyDebt).HasPrecision(18, 2).HasDefaultValue(0m);
            entity.Property(x => x.Verdict).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.Property(x => x.AttachmentPath).HasMaxLength(400);
            entity.Property(x => x.AttachmentFileName).HasMaxLength(255);
            entity.Property(x => x.AttachmentSha256).HasMaxLength(64);
            entity.Property(x => x.ReviewedByUserId).HasMaxLength(100).IsRequired();
            entity.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.CustomerId, x.ReviewedAtUtc });
        });

        modelBuilder.Entity<CashRegisterCut>(entity =>
        {
            entity.ToTable("CORTECAJA");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.ClosedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CashTotal).HasPrecision(18, 2);
            entity.Property(x => x.CreditCardTotal).HasPrecision(18, 2);
            entity.Property(x => x.DebitCardTotal).HasPrecision(18, 2);
            entity.Property(x => x.TransferTotal).HasPrecision(18, 2);
            entity.Property(x => x.WalletTotal).HasPrecision(18, 2);
            entity.Property(x => x.GrandTotal).HasPrecision(18, 2);
            entity.Property(x => x.CountedCash).HasPrecision(18, 2);
            entity.Property(x => x.CashDifference).HasPrecision(18, 2);
            entity.Property(x => x.Notes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.Ignore(x => x.IsShift);
            entity.Property(x => x.CashierUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.OpenedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.OpeningFloat).HasPrecision(18, 2);
            entity.Property(x => x.ExpectedCash).HasPrecision(18, 2);
            entity.Property(x => x.DeclaredCard).HasPrecision(18, 2);
            entity.Property(x => x.DeclaredTransfer).HasPrecision(18, 2);
            entity.Property(x => x.CardDifference).HasPrecision(18, 2);
            entity.Property(x => x.TransferDifference).HasPrecision(18, 2);
            entity.Property(x => x.DifferenceReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.ApprovedByUserId).HasMaxLength(100).IsRequired(false);
            entity.HasMany(x => x.Movements).WithOne().HasForeignKey(x => x.CashRegisterCutId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Counts).WithOne().HasForeignKey(x => x.CashRegisterCutId).OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.WarehouseId, x.BusinessDate, x.Sequence }).IsUnique();
            // Un cajero tiene a lo más un turno abierto.
            entity.HasIndex(x => x.CashierUserId).IsUnique().HasFilter("[CashierUserId] IS NOT NULL AND [Status] = 'Open'")
                .HasDatabaseName("UX_CORTECAJA_CashierOpen");
        });

        modelBuilder.Entity<CashMovement>(entity =>
        {
            entity.ToTable("MOVIMIENTOSCAJA");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.Reason).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Reference).HasMaxLength(60).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.HasOne<TreasuryAccount>().WithMany().HasForeignKey(x => x.TreasuryAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreasuryMovement>().WithMany().HasForeignKey(x => x.TreasuryMovementId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.CashRegisterCutId);
        });

        modelBuilder.Entity<QuarantineItem>(entity =>
        {
            entity.ToTable("CUARENTENA");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitCost).HasPrecision(18, 4);
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.ResolutionNotes).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.ResolvedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.SalesReturnLine).WithMany().HasForeignKey(x => x.SalesReturnLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.WarehouseId, x.Status });
            entity.HasIndex(x => x.SalesReturnLineId);
        });

        modelBuilder.Entity<SupplierReturn>(entity =>
        {
            entity.ToTable("DEVOLUCIONESPROVEEDOR");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Ignore(x => x.OpenCredit);
            entity.Property(x => x.FolioPrefix).HasMaxLength(Digipac.Services.Folios.PrefixMaxLength).IsRequired(false);
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.CreditAmount).HasPrecision(18, 2);
            entity.Property(x => x.SettledAmount).HasPrecision(18, 2);
            entity.Property(x => x.RequestedByUserId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ApprovedByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CancelledByUserId).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.CancellationReason).HasMaxLength(500).IsRequired(false);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.PurchaseReceipt).WithMany().HasForeignKey(x => x.PurchaseReceiptId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.SupplierReturnId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Settlements).WithOne().HasForeignKey(x => x.SupplierReturnId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.SupplierId, x.Status });
            entity.HasIndex(x => x.PurchaseReceiptId);
        });

        modelBuilder.Entity<SupplierReturnLine>(entity =>
        {
            entity.ToTable("PARTIDASDEVOLUCIONPROVEEDOR");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Quantity).HasPrecision(18, 3);
            entity.Property(x => x.UnitCostMxn).HasPrecision(18, 4);
            entity.Property(x => x.TotalMxn).HasPrecision(18, 2);
            entity.HasOne<PurchaseReceiptLine>().WithMany().HasForeignKey(x => x.PurchaseReceiptLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Material>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryMovement>().WithMany().HasForeignKey(x => x.InventoryMovementId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.SupplierReturnId);
            entity.HasIndex(x => x.PurchaseReceiptLineId);
        });

        modelBuilder.Entity<SupplierReturnSettlement>(entity =>
        {
            entity.ToTable("APLICACIONESDEVOLUCIONPROVEEDOR");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.Reference).HasMaxLength(60).IsRequired(false);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();
            entity.HasOne<SupplierInvoice>().WithMany().HasForeignKey(x => x.SupplierInvoiceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreasuryMovement>().WithMany().HasForeignKey(x => x.TreasuryMovementId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.SupplierReturnId);
            entity.HasIndex(x => x.SupplierInvoiceId);
        });

        modelBuilder.Entity<CashCount>(entity =>
        {
            entity.ToTable("ARQUEOSCAJA");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DenominationsJson).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.CountedTotal).HasPrecision(18, 2);
            entity.Property(x => x.CountedByUserId).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => x.CashRegisterCutId);
        });

        modelBuilder.Entity<AccountingEntry>(entity =>
        {
            entity.ToTable("POLIZASCONTABLES");
            entity.HasKey(x => x.Id);
            entity.Ignore(x => x.Folio);
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Concept).HasMaxLength(300).IsRequired();
            entity.Property(x => x.SourceType).HasMaxLength(30).IsRequired();
            entity.Property(x => x.SourceId).HasMaxLength(50).IsRequired();
            entity.Property(x => x.CreatedByUserId).HasMaxLength(100).IsRequired();

            entity.HasOne<DeliveryOrder>().WithMany().HasForeignKey(x => x.DeliveryOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.AccountingEntryId).OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.EntryDate);
            entity.HasIndex(x => new { x.SourceType, x.SourceId });
            entity.HasIndex(x => x.DeliveryOrderId);
        });

        modelBuilder.Entity<AccountingEntryLine>(entity =>
        {
            entity.ToTable("POLIZASCONTABLESDETALLE");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.AccountCode).HasMaxLength(20).IsRequired();
            entity.Property(x => x.AccountName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Debit).HasPrecision(18, 2);
            entity.Property(x => x.Credit).HasPrecision(18, 2);
            entity.Property(x => x.Description).HasMaxLength(300).IsRequired(false);
            entity.HasIndex(x => x.AccountCode);
        });
    }

    /// <summary>
    /// Días de calendario de negocio, no instantes: se guardan y devuelven sin zona ("2026-11-08T00:00:00").
    /// Marcados como UTC, el navegador (UTC-6) los mostraría como el día anterior.
    /// </summary>
    private static readonly HashSet<string> CalendarDateProperties =
    [
        nameof(DeliveryOrder.ScheduledDate),
        nameof(InventoryAuditOrder.OverdueNotifiedDate),
        nameof(BankStatementLine.PostedDate),
        nameof(Load.RouteDate),
        nameof(PartialDelivery.RescheduledDate),
        nameof(PriceList.ValidFrom),
        nameof(PriceList.ValidTo),
        nameof(AccountReceivable.DueDate),
        nameof(CashRegisterCut.BusinessDate),
        nameof(AccountingEntry.EntryDate),
        nameof(Quote.ValidUntil)
    ];

    private static readonly ValueConverter<DateTime, DateTime> UtcConverter = new(
        value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static readonly ValueConverter<DateTime?, DateTime?> NullableUtcConverter = new(
        value => value.HasValue
            ? (value.Value.Kind == DateTimeKind.Local ? value.Value.ToUniversalTime() : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc))
            : value,
        value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);

    /// <summary>
    /// Todos los instantes se escriben en UTC y se leen con Kind = Utc, para que la API los serialice con "Z".
    /// No cambia el esquema, solo el Kind en memoria.
    /// </summary>
    private static void ApplyUtcDateTimeConvention(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (CalendarDateProperties.Contains(property.Name))
                {
                    continue;
                }

                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(UtcConverter);
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(NullableUtcConverter);
                }
            }
        }
    }
}
