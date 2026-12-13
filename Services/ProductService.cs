using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using InventarioRepuestos.Data;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Services
{
    public class ProductService
    {
        private readonly AppDbContext _context;

        // El AppDbContext se recibe por el constructor (en vez de usar App.DbContext
        // directamente adentro de cada método). Esto se llama "inyección de dependencias":
        // hace que el Service sea más fácil de probar y de reutilizar, porque no depende
        // de una única instancia global fija.
        public ProductService(AppDbContext context)
        {
            _context = context;
        }

        // ---------------- CRUD BÁSICO ----------------

        public void Crear(Product producto)
        {
            _context.Products.Add(producto);
            _context.SaveChanges();
        }

        public Product? ObtenerPorId(int id)
        {
            return _context.Products
                .Include(p => p.Category)
                .Include(p => p.Compatibilidades)
                    .ThenInclude(pc => pc.MotorcycleModel)
                .Include(p => p.ReferenciasProveedor)
                    .ThenInclude(spr => spr.Supplier)
                .FirstOrDefault(p => p.Id == id);
        }

        public List<Product> ObtenerTodos()
        {
            // Include(p => p.Compatibilidades) - sin esto, la propiedad
            // calculada Product.TextoCompatibilidad siempre mostraría "Sin
            // compatibilidad" en el Catálogo, aunque el producto SÍ tenga
            // modelos asignados en la base de datos (porque la lista llegaría
            // vacía por defecto, no cargada).
            return _context.Products
                .Include(p => p.Category)
                .Include(p => p.Compatibilidades)
                .Where(p => p.Activo)     // por defecto, solo los activos
                .ToList();
        }

        public void Actualizar(Product producto)
        {
            _context.Products.Update(producto);
            _context.SaveChanges();
        }

        // "Eliminar" en realidad DESACTIVA el producto, para no perder su historial
        // de compras/ventas/movimientos ya asociado (Product.Activo ya existe para esto).
        public void Desactivar(int id)
        {
            var producto = _context.Products.Find(id);
            if (producto is null) return;   // si no existe, no hacemos nada

            producto.Activo = false;
            _context.SaveChanges();
        }

        // ---------------- MÉTODOS DE NEGOCIO ----------------

        // Búsqueda por nombre: "farola boxer" trae TODAS las marcas que coincidan
        // (Kanuni, Ayco, etc.), cada una como su propio Product independiente.
        // ToLower() en ambos lados: Postgres distingue mayúsculas/minúsculas por defecto,
        // así que sin esto "farola" no encontraría "Farola" guardado en la base de datos.
        public List<Product> BuscarPorNombre(string texto)
        {
            string textoBusqueda = texto.ToLower();

            return _context.Products
                .Include(p => p.Category)
                .Include(p => p.Compatibilidades)   // Misma razón que en ObtenerTodos()
                .Where(p => p.Activo && p.Nombre.ToLower().Contains(textoBusqueda))
                .ToList();
        }

        // Búsqueda combinada para Gestión de Productos: sirve tanto para
        // escribir el nombre como el SKU (ej. "IMCRB24"). No distingue
        // mayúsculas/minúsculas y solo devuelve productos activos.
        public List<Product> BuscarPorNombreOSku(string texto)
        {
            string textoBusqueda = (texto ?? string.Empty).Trim().ToLower();

            return _context.Products
                .Include(p => p.Category)
                .Include(p => p.Compatibilidades)
                .Where(p => p.Activo &&
                       (p.Nombre.ToLower().Contains(textoBusqueda) ||
                        p.Sku.ToLower().Contains(textoBusqueda)))
                .ToList();
        }

        public List<Product> ObtenerPorCategoria(int categoryId)
        {
            return _context.Products
                .Where(p => p.Activo && p.CategoryId == categoryId)
                .ToList();
        }

        // Productos por debajo de su stock mínimo -> para alertas de reposición
        public List<Product> ProductosConStockBajo()
        {
            return _context.Products
                .Where(p => p.Activo && p.StockActual <= p.StockMinimo)
                .ToList();
        }

        // "¿Para qué modelos de moto sirve este producto?" - vista desde Product
        // (complementa a MotorcycleModelService.ObtenerCompatibilidades, que es
        // la misma tabla ProductCompatibilities mirada desde el otro lado)
        public List<ProductCompatibility> ObtenerModelosCompatibles(int productId)
        {
            return _context.ProductCompatibilities
                .Include(pc => pc.MotorcycleModel)
                .Where(pc => pc.ProductId == productId)
                .ToList();
        }

        // "¿A qué proveedores le compro este producto, y con qué código/costo cada uno?"
        // - vista desde Product (complementa a SupplierService.BuscarPorReferencia,
        // que es la misma tabla SupplierProductReferences mirada desde el proveedor)
        public List<SupplierProductReference> ObtenerReferenciasProveedor(int productId)
        {
            return _context.SupplierProductReferences
                .Include(spr => spr.Supplier)
                .Where(spr => spr.ProductId == productId)
                .ToList();
        }

        //Cuántos productos activos hay en total
        public int ContarProductosActivos()
        {
            return _context.Products.Count(p => p.Activo);
        }

        //sumar el stock actual de todos los productos activos
        public decimal SumarStockActual()
        {
            return _context.Products.Where(p => p.Activo).Sum(p => p.StockActual);
        }

        // La lista de marcas DISTINTAS que existen en el catálogo, para
        // el ComboBox de filtro del Catálogo. Distinct() quita los repetidos
        // (si tienes 55 productos "Kanuni", esto devuelve "Kanuni" una sola vez).
        // OrderBy() para que salgan alfabéticas en el desplegable, no en
        // cualquier orden aleatorio.
        public List<string> ObtenerMarcasDisponibles()
        {
            return _context.Products
                .Where(p => p.Activo)
                .Select(p => p.Marca)
                .Distinct()
                .OrderBy(m => m)
                .ToList();
        }
    }
}