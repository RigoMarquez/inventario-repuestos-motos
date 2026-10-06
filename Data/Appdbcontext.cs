using Microsoft.EntityFrameworkCore;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<MotorcycleModel> MotorcycleModels => Set<MotorcycleModel>();
        public DbSet<ProductCompatibility> ProductCompatibilities => Set<ProductCompatibility>();
        public DbSet<Supplier> Suppliers => Set<Supplier>();
        public DbSet<SupplierProductReference> SupplierProductReferences => Set<SupplierProductReference>();
        public DbSet<SupplierProductReferenceComponent> SupplierProductReferenceComponents => Set<SupplierProductReferenceComponent>();
        public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
        public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
        public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
        public DbSet<Sale> Sales => Set<Sale>();
        public DbSet<SaleItem> SaleItems => Set<SaleItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ----- Category: árbol auto-referenciado -----
            modelBuilder.Entity<Category>()
                .HasOne(c => c.Parent)
                .WithMany(c => c.Subcategorias)
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.Restrict); // evita borrar en cascada categorías padre por error

            // ----- Product -----
            modelBuilder.Entity<Product>()
                .HasIndex(p => p.Sku)
                .IsUnique();

            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Productos)
                .HasForeignKey(p => p.CategoryId);

            // ----- ProductCompatibility: clave compuesta N:M -----
            modelBuilder.Entity<ProductCompatibility>()
                .HasKey(pc => new { pc.ProductId, pc.MotorcycleModelId });

            modelBuilder.Entity<ProductCompatibility>()
                .HasOne(pc => pc.Product)
                .WithMany(p => p.Compatibilidades)
                .HasForeignKey(pc => pc.ProductId);

            modelBuilder.Entity<ProductCompatibility>()
                .HasOne(pc => pc.MotorcycleModel)
                .WithMany(m => m.Compatibilidades)
                .HasForeignKey(pc => pc.MotorcycleModelId);

            // ----- SupplierProductReference: la tabla de equivalencias -----
            // Un mismo producto no puede tener dos referencias distintas para el MISMO proveedor
            modelBuilder.Entity<SupplierProductReference>()
                .HasIndex(spr => new { spr.SupplierId, spr.ReferenciaProveedor })
                .IsUnique();

            modelBuilder.Entity<SupplierProductReference>()
                .HasOne(spr => spr.Product)
                .WithMany(p => p.ReferenciasProveedor)
                .HasForeignKey(spr => spr.ProductId)
                .IsRequired(false);   // NUEVO (Fase 1): puede ser un paquete sin producto único

            modelBuilder.Entity<SupplierProductReference>()
                .HasOne(spr => spr.Supplier)
                .WithMany(s => s.Referencias)
                .HasForeignKey(spr => spr.SupplierId);

            // NUEVO (Fase 1): componentes del código del proveedor (los "paquetes").
            // Un mismo producto no puede repetirse dentro de una misma referencia.
            modelBuilder.Entity<SupplierProductReferenceComponent>()
                .HasIndex(c => new { c.SupplierProductReferenceId, c.ProductId })
                .IsUnique();

            modelBuilder.Entity<SupplierProductReferenceComponent>()
                .HasOne(c => c.SupplierProductReference)
                .WithMany(r => r.Componentes)
                .HasForeignKey(c => c.SupplierProductReferenceId);

            modelBuilder.Entity<SupplierProductReferenceComponent>()
                .HasOne(c => c.Product)
                .WithMany()
                .HasForeignKey(c => c.ProductId);

            // ----- PurchaseOrder / PurchaseOrderItem -----
            modelBuilder.Entity<PurchaseOrder>()
                .HasOne(po => po.Supplier)
                .WithMany(s => s.Ordenes)
                .HasForeignKey(po => po.SupplierId);

            modelBuilder.Entity<PurchaseOrderItem>()
                .HasOne(poi => poi.PurchaseOrder)
                .WithMany(po => po.Items)
                .HasForeignKey(poi => poi.PurchaseOrderId);

            modelBuilder.Entity<PurchaseOrderItem>()
                .HasOne(poi => poi.Product)
                .WithMany()
                .HasForeignKey(poi => poi.ProductId);

            // ----- InventoryMovement -----
            modelBuilder.Entity<InventoryMovement>()
                .HasOne(im => im.Product)
                .WithMany(p => p.Movimientos)
                .HasForeignKey(im => im.ProductId);

            // Relación opcional con PurchaseOrder (si el movimiento vino de una compra)
            modelBuilder.Entity<InventoryMovement>()
                .HasOne(im => im.PurchaseOrder)
                .WithMany(po => po.MovimientosGenerados)
                .HasForeignKey(im => im.PurchaseOrderId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            // Relación opcional con Sale (si el movimiento vino de una venta)
            modelBuilder.Entity<InventoryMovement>()
                .HasOne(im => im.Sale)
                .WithMany(s => s.MovimientosGenerados)
                .HasForeignKey(im => im.SaleId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            // ----- Sale / SaleItem -----
            modelBuilder.Entity<SaleItem>()
                .HasOne(si => si.Sale)
                .WithMany(s => s.Items)
                .HasForeignKey(si => si.SaleId);

            modelBuilder.Entity<SaleItem>()
                .HasOne(si => si.Product)
                .WithMany()
                .HasForeignKey(si => si.ProductId);

            // Precisión decimal (evita el default de precision 18,2 quedar corto o inconsistente)
            foreach (var property in modelBuilder.Model.GetEntityTypes()
                         .SelectMany(t => t.GetProperties())
                         .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                property.SetColumnType("decimal(18,4)");
            }
        }
    }
}
