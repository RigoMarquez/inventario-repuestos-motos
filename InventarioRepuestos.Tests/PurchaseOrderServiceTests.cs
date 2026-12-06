using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.Tests;

public class PurchaseOrderServiceTests
{
    [Fact]
    public void RegistrarCompra_ProrrateaFleteEImpuestoPorValor()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var proveedor = TestDb.CrearProveedor(db, totalLineaIncluyeIva: false);
        var productoA = TestDb.CrearProducto(db, categoria.Id, "SKU-P1", stock: 0, costoPromedio: 0);
        var productoB = TestDb.CrearProducto(db, categoria.Id, "SKU-P2", stock: 5, costoPromedio: 40_000);

        var orden = new PurchaseOrder
        {
            SupplierId = proveedor.Id,
            Fecha = DateTime.UtcNow,
            Flete = 10_000,
            Impuesto = 19_000,
            Items = new List<PurchaseOrderItem>
            {
                new() { ProductId = productoA.Id, Cantidad = 1, TotalFactura = 100_000 },
                new() { ProductId = productoB.Id, Cantidad = 2, TotalFactura = 100_000 }
            }
        };

        var servicio = new PurchaseOrderService(db);
        servicio.RegistrarCompra(orden, "tester");

        // factor = 1 + (10.000 + 19.000) / 200.000 = 1,145
        Assert.Equal(114_500m, orden.Items[0].CostoUnitarioFinal);
        Assert.Equal(57_250m, orden.Items[1].CostoUnitarioFinal);

        Assert.Equal(1m, productoA.StockActual);
        Assert.Equal(114_500m, productoA.CostoPromedio);
        Assert.Equal(7m, productoB.StockActual);
        Assert.Equal(44_928.5714m, productoB.CostoPromedio, 4);

        Assert.Equal(EstadoOrden.Recibida, orden.Estado);
        Assert.Equal(2, db.InventoryMovements.Count());
        Assert.All(db.InventoryMovements, m => Assert.Equal(TipoMovimiento.Entrada, m.Tipo));
    }

    [Fact]
    public void RegistrarCompra_ProveedorConIvaIncluido_NoProrrateaIva()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var proveedor = TestDb.CrearProveedor(db, totalLineaIncluyeIva: true);
        var productoA = TestDb.CrearProducto(db, categoria.Id, "SKU-P3");
        var productoB = TestDb.CrearProducto(db, categoria.Id, "SKU-P4");

        var orden = new PurchaseOrder
        {
            SupplierId = proveedor.Id,
            Fecha = DateTime.UtcNow,
            Flete = 0,
            Impuesto = 19_000,
            Items = new List<PurchaseOrderItem>
            {
                new() { ProductId = productoA.Id, Cantidad = 1, TotalFactura = 100_000 },
                new() { ProductId = productoB.Id, Cantidad = 2, TotalFactura = 100_000 }
            }
        };

        var servicio = new PurchaseOrderService(db);
        servicio.RegistrarCompra(orden, "tester");

        // El IVA ya viene dentro del TotalFactura: no se vuelve a repartir.
        Assert.Equal(100_000m, orden.Items[0].CostoUnitarioFinal);
        Assert.Equal(50_000m, orden.Items[1].CostoUnitarioFinal);
    }

    [Fact]
    public void RegistrarCompra_LineaEnCero_QuedaConCostoCero()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var proveedor = TestDb.CrearProveedor(db, totalLineaIncluyeIva: false);
        var productoA = TestDb.CrearProducto(db, categoria.Id, "SKU-P5");
        var productoB = TestDb.CrearProducto(db, categoria.Id, "SKU-P6");

        var orden = new PurchaseOrder
        {
            SupplierId = proveedor.Id,
            Fecha = DateTime.UtcNow,
            Flete = 10_000,
            Items = new List<PurchaseOrderItem>
            {
                new() { ProductId = productoA.Id, Cantidad = 1, TotalFactura = 100_000 },
                new() { ProductId = productoB.Id, Cantidad = 1, TotalFactura = 0 }
            }
        };

        var servicio = new PurchaseOrderService(db);
        servicio.RegistrarCompra(orden, "tester");

        // factor = 1 + 10.000 / 100.000 = 1,10
        Assert.Equal(110_000m, orden.Items[0].CostoUnitarioFinal);
        Assert.Equal(0m, orden.Items[1].CostoUnitarioFinal);
    }
}
