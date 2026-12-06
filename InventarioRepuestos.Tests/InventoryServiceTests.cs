using InventarioRepuestos.Models;
using InventarioRepuestos.Services;

namespace InventarioRepuestos.Tests;

public class InventoryServiceTests
{
    [Fact]
    public void AjustePositivo_SinCosto_MantieneElCostoPromedio()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var producto = TestDb.CrearProducto(
            db, categoria.Id, "SKU-AJ-1", stock: 2, costoPromedio: 50_000);

        var servicio = new InventoryService(db);
        servicio.RegistrarAjuste(producto.Id, 3, TipoMovimiento.AjustePositivo, "tester", "conteo físico");

        Assert.Equal(5m, producto.StockActual);
        Assert.Equal(50_000m, producto.CostoPromedio);

        var movimiento = db.InventoryMovements.Single();
        Assert.Equal(TipoMovimiento.AjustePositivo, movimiento.Tipo);
        Assert.Equal(3m, movimiento.Cantidad);
        Assert.Equal("Ajuste manual", movimiento.Origen);
    }

    [Fact]
    public void AjustePositivo_ConCosto_RecalculaElPromedioPonderado()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var producto = TestDb.CrearProducto(
            db, categoria.Id, "SKU-AJ-2", stock: 2, costoPromedio: 50_000);

        var servicio = new InventoryService(db);
        servicio.RegistrarAjuste(producto.Id, 3, TipoMovimiento.AjustePositivo, "tester", null, 70_000);

        // (2 * 50.000 + 3 * 70.000) / 5 = 62.000
        Assert.Equal(5m, producto.StockActual);
        Assert.Equal(62_000m, producto.CostoPromedio);
    }

    [Fact]
    public void AjusteNegativo_NoCambiaElCostoPromedio()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var producto = TestDb.CrearProducto(
            db, categoria.Id, "SKU-AJ-3", stock: 5, costoPromedio: 60_000);

        var servicio = new InventoryService(db);
        servicio.RegistrarAjuste(producto.Id, 2, TipoMovimiento.AjusteNegativo, "tester", "merma");

        Assert.Equal(3m, producto.StockActual);
        Assert.Equal(60_000m, producto.CostoPromedio);
    }

    [Fact]
    public void AjusteNegativo_MayorAlStock_LanzaErrorYNoModifica()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var producto = TestDb.CrearProducto(
            db, categoria.Id, "SKU-AJ-4", stock: 1, costoPromedio: 60_000);

        var servicio = new InventoryService(db);

        Assert.Throws<InvalidOperationException>(() =>
            servicio.RegistrarAjuste(producto.Id, 2, TipoMovimiento.AjusteNegativo, "tester"));

        Assert.Equal(1m, producto.StockActual);
        Assert.Empty(db.InventoryMovements);
    }
}
