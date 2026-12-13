using InventarioRepuestos.Services;

namespace InventarioRepuestos.Tests;

public class ProductServiceTests
{
    [Fact]
    public void BuscarPorNombreOSku_EncuentraPorSkuYPorNombre_SinImportarMayusculas()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        TestDb.CrearProducto(db, categoria.Id, "IMCRB24", precioVenta: 200_000);
        TestDb.CrearProducto(db, categoria.Id, "IMGUA9", precioVenta: 12_000);

        var servicio = new ProductService(db);

        Assert.Single(servicio.BuscarPorNombreOSku("IMCRB24"));
        Assert.Single(servicio.BuscarPorNombreOSku("imcrb24"));
        Assert.Single(servicio.BuscarPorNombreOSku("IMCRB"));
        Assert.Single(servicio.BuscarPorNombreOSku("producto imgua9"));
        Assert.Single(servicio.BuscarPorNombreOSku("PRODUCTO IMGUA9"));
    }

    [Fact]
    public void BuscarPorNombreOSku_NoDevuelveProductosInactivos()
    {
        using var db = TestDb.Crear();
        var categoria = TestDb.CrearCategoria(db);
        var inactivo = TestDb.CrearProducto(db, categoria.Id, "SKU-OLD");
        inactivo.Activo = false;
        db.SaveChanges();

        var servicio = new ProductService(db);

        Assert.Empty(servicio.BuscarPorNombreOSku("SKU-OLD"));
    }
}
