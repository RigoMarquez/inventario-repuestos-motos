using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.Tests;

public class SaleServiceTests
{
    [Fact]
    public void RegistrarVenta_ConDescuento_CalculaTotalNetoYDescuentaStock()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var producto = TestDb.CrearProducto(
            db, categoria.Id, "SKU-001", stock: 5, costoPromedio: 80_000, precioVenta: 120_000);

        var servicio = new SaleService(db);
        var venta = new Sale
        {
            Descuento = 5_000,
            Items = new List<SaleItem>
            {
                new() { ProductId = producto.Id, Cantidad = 1, PrecioUnitario = 120_000 }
            }
        };

        servicio.RegistrarVenta(venta, "tester");

        Assert.Equal(120_000m, venta.Subtotal);
        Assert.Equal(5_000m, venta.Descuento);
        Assert.Equal(115_000m, venta.Total);
        Assert.Equal(4.17m, venta.PorcentajeDescuento);
        Assert.True(venta.TieneDescuento);
        Assert.Equal(4m, producto.StockActual);
        Assert.Equal($"V-{venta.Id:D6}", venta.NumeroFactura);

        var movimiento = db.InventoryMovements.Single(m => m.SaleId == venta.Id);
        Assert.Equal(TipoMovimiento.Salida, movimiento.Tipo);
        Assert.Equal(1m, movimiento.Cantidad);
        Assert.Contains($"Venta ID: {venta.Id}", movimiento.Nota);
    }

    [Fact]
    public void RegistrarVenta_SinDescuento_TotalIgualAlSubtotal()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var producto = TestDb.CrearProducto(db, categoria.Id, "SKU-002", stock: 3);

        var servicio = new SaleService(db);
        var venta = new Sale
        {
            Items = new List<SaleItem>
            {
                new() { ProductId = producto.Id, Cantidad = 2, PrecioUnitario = 50_000 }
            }
        };

        servicio.RegistrarVenta(venta, "tester");

        Assert.Equal(100_000m, venta.Subtotal);
        Assert.Equal(0m, venta.Descuento);
        Assert.Equal(100_000m, venta.Total);
        Assert.False(venta.TieneDescuento);
        Assert.Equal(1m, producto.StockActual);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(120_000)]
    [InlineData(130_000)]
    public void RegistrarVenta_DescuentoInvalido_NoModificaNada(decimal descuento)
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var producto = TestDb.CrearProducto(db, categoria.Id, "SKU-003", stock: 5);

        var servicio = new SaleService(db);
        var venta = new Sale
        {
            Descuento = descuento,
            Items = new List<SaleItem>
            {
                new() { ProductId = producto.Id, Cantidad = 1, PrecioUnitario = 120_000 }
            }
        };

        Assert.Throws<InvalidOperationException>(() => servicio.RegistrarVenta(venta, "tester"));

        Assert.Equal(5m, producto.StockActual);
        Assert.Empty(db.Sales);
        Assert.Empty(db.InventoryMovements);
    }

    [Fact]
    public void RegistrarVenta_StockInsuficienteEnUnItem_NoDescuentaLosDemas()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var conStock = TestDb.CrearProducto(db, categoria.Id, "SKU-004", stock: 5);
        var sinStock = TestDb.CrearProducto(db, categoria.Id, "SKU-005", stock: 0);

        var servicio = new SaleService(db);
        var venta = new Sale
        {
            Items = new List<SaleItem>
            {
                new() { ProductId = conStock.Id, Cantidad = 1, PrecioUnitario = 10_000 },
                new() { ProductId = sinStock.Id, Cantidad = 1, PrecioUnitario = 10_000 }
            }
        };

        Assert.Throws<InvalidOperationException>(() => servicio.RegistrarVenta(venta, "tester"));

        Assert.Equal(5m, conStock.StockActual);
        Assert.Equal(0m, sinStock.StockActual);
        Assert.Empty(db.Sales);
        Assert.Empty(db.InventoryMovements);
    }
}
