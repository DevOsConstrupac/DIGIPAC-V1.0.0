using LOGAPI_CON.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace LOGAPI_CON.Data;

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



    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<DeliveryOrder>(entity =>
        {
            entity.ToTable("DELIVERYORDER");
            entity.HasKey(x => x.Id);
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
            entity.Property(x => x.ReturnLatitude).HasPrecision(9, 6).IsRequired(false);
            entity.Property(x => x.ReturnLongitude).HasPrecision(9, 6).IsRequired(false);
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
            entity.Property(x => x.Type).HasMaxLength(20).IsRequired().HasDefaultValue(WarehouseTypes.Warehouse);
            entity.Property(x => x.Latitude).HasPrecision(9, 6).IsRequired(false);
            entity.Property(x => x.Longitude).HasPrecision(9, 6).IsRequired(false);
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
            // Enums como entero (Low=1…Critical=4, New=1…Closed=4).
            entity.Property(x => x.Priority).HasConversion<int>().IsRequired();
            entity.Property(x => x.Status).HasConversion<int>().IsRequired();
            entity.Property(x => x.Category).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ReportedByUserId).HasMaxLength(50).IsRequired(false);
            entity.Property(x => x.AssignedToUserId).HasMaxLength(50).IsRequired(false);
            entity.Property(x => x.ResolutionNotes).HasMaxLength(2000).IsRequired(false);
            // Incidentes automáticos (TicketSource.System) generados por el manejador global de excepciones.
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
            // Analítica: rango de fechas, por material y por sucursal.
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

        ApplyUtcDateTimeConvention(modelBuilder);
    }

    /// <summary>
    /// Columnas que representan un día de calendario de negocio (no un instante). Se guardan y se
    /// devuelven sin zona ("2026-11-08T00:00:00"): si se marcaran como UTC, el navegador (UTC-6) las
    /// mostraría como el día anterior.
    /// </summary>
    private static readonly HashSet<string> CalendarDateProperties =
    [
        nameof(DeliveryOrder.ScheduledDate),
        nameof(Load.RouteDate),
        nameof(PartialDelivery.RescheduledDate),
        nameof(PriceList.ValidFrom),
        nameof(PriceList.ValidTo)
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
    /// Todos los instantes (CreatedAt, ChangedAt, *AtUtc…) se escriben en UTC y se leen con
    /// Kind = Utc, así la API los serializa con "Z" y el frontend los convierte bien a hora local.
    /// No cambia el esquema (datetime2 sigue igual): solo el Kind en memoria.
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
