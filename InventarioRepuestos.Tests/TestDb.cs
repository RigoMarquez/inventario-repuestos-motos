using InventarioRepuestos.Data;
using InventarioRepuestos.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioRepuestos.Tests;

internal static class TestDb
{
    public static AppDbContext Crear()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    public static Category CrearCategoria(AppDbContext db)
    {
        var categoria = new Category { Nombre = "Categoría demo" };
        db.Categories.Add(categoria);
        db.SaveChanges();
        return categoria;
    }

    public static Product CrearProducto(
        AppDbContext db,
        int categoriaId,
        string sku,
        decimal stock = 0,
        decimal costoPromedio = 0,
        decimal precioVenta = 100_000)
    {
        var producto = new Product
        {
            Sku = sku,
            Nombre = $"Producto {sku}",
            Marca = "Demo",
            CategoryId = categoriaId,
            StockActual = stock,
            CostoPromedio = costoPromedio,
            PrecioVenta = precioVenta,
            Activo = true
        };

        db.Products.Add(producto);
        db.SaveChanges();
        return producto;
    }

    public static Supplier CrearProveedor(
        AppDbContext db,
        bool totalLineaIncluyeIva,
        string nombre = "Proveedor Demo")
    {
        var proveedor = new Supplier
        {
            Nombre = nombre,
            ColumnaDescuentoEsReal = true,
            TotalLineaIncluyeIva = totalLineaIncluyeIva,
            FleteEsLineaDeProducto = false
        };

        db.Suppliers.Add(proveedor);
        db.SaveChanges();
        return proveedor;
    }
}
