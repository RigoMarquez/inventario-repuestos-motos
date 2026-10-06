using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using InventarioRepuestos.Data;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Services
{
    public class SupplierService
    {
        private readonly AppDbContext _context;

        public SupplierService(AppDbContext context)
        {
            _context = context;
        }

        // ---------------- CRUD BÁSICO ----------------

        public void Crear(Supplier proveedor)
        {
            _context.Suppliers.Add(proveedor);
            _context.SaveChanges();
        }

        public Supplier? ObtenerPorId(int id)
        {
            return _context.Suppliers.FirstOrDefault(s => s.Id == id);
        }

        public List<Supplier> ObtenerTodos()
        {
            return _context.Suppliers.ToList();
        }
        //proveedores registrados (conteo)
        public int ContarProveedores()
        {
            return _context.Suppliers.Count();
        }

        public void Actualizar(Supplier proveedor)
        {
            _context.Suppliers.Update(proveedor);
            _context.SaveChanges();
        }

        // ---------------- MÉTODOS DE NEGOCIO ----------------

        // Útil para el futuro importador: "este archivo dice que es de Kanuni,
        // ¿cuál Supplier es ese en mi base de datos?"
        // ToLower() en ambos lados por la misma razón que en ProductService:
        // Postgres distingue mayúsculas/minúsculas por defecto.
        public Supplier? ObtenerPorNombre(string nombre)
        {
            string nombreBusqueda = nombre.ToLower();
            return _context.Suppliers
                .FirstOrDefault(s => s.Nombre.ToLower() == nombreBusqueda);
        }

        // Trae un proveedor junto con TODO su catálogo de referencias
        // (para pantallas tipo "todo lo que le compro a Kanuni, con sus códigos")
        public Supplier? ObtenerConReferencias(int id)
        {
            return _context.Suppliers
                .Include(s => s.Referencias)
                    .ThenInclude(r => r.Product)
                .FirstOrDefault(s => s.Id == id);
        }

        // Trae un proveedor junto con su historial de pedidos de compra
        public Supplier? ObtenerConOrdenes(int id)
        {
            return _context.Suppliers
                .Include(s => s.Ordenes)
                    .ThenInclude(o => o.Items)
                .FirstOrDefault(s => s.Id == id);
        }

        // ---------------- TABLA DE EQUIVALENCIAS (SupplierProductReference) ----------------

        // EL MÉTODO MÁS IMPORTANTE PARA EL FUTURO IMPORTADOR (Paso 7):
        // "Este proveedor me manda el código KAN-4521, ¿a cuál de mis productos corresponde?"
        // Si devuelve null, significa que este código todavía no está registrado
        // (producto nuevo, nunca visto) - ahí es donde el sistema pediría completar
        // los datos manualmente una sola vez.
        public SupplierProductReference? BuscarPorReferencia(int supplierId, string referenciaProveedor)
        {
            return _context.SupplierProductReferences
                .Include(spr => spr.Product)
                .FirstOrDefault(spr => spr.SupplierId == supplierId
                                    && spr.ReferenciaProveedor == referenciaProveedor);
        }

        // ---------------- COMPONENTES / PAQUETES (Fase 2) ----------------

        // Componentes de un código del proveedor:
        // - Si la referencia TIENE componentes -> esos (es un paquete).
        // - Si NO tiene componentes pero SÍ ProductId -> 1 componente sintético
        //   (1 unidad, 100%). Es el respaldo para las referencias cargadas por SQL.
        // - Si el código no existe -> null.
        public List<SupplierProductReferenceComponent>? ObtenerComponentes(int supplierId, string referenciaProveedor)
        {
            var referencia = _context.SupplierProductReferences
                .Include(r => r.Componentes)
                    .ThenInclude(c => c.Product)
                .Include(r => r.Product)
                .FirstOrDefault(r => r.SupplierId == supplierId
                                  && r.ReferenciaProveedor == referenciaProveedor);

            if (referencia is null) return null;

            if (referencia.Componentes.Any())
                return referencia.Componentes.ToList();

            if (referencia.Product is not null)
                return new List<SupplierProductReferenceComponent>
                {
                    new SupplierProductReferenceComponent
                    {
                        ProductId = referencia.Product.Id,
                        Product = referencia.Product,
                        UnidadesPorPaquete = 1,
                        PorcentajeCosto = 100
                    }
                };

            return new List<SupplierProductReferenceComponent>();
        }

        // Crea o reemplaza el paquete de un código del proveedor.
        // Deja ProductId = null: los componentes son la verdad (el respaldo por
        // ProductId solo aplica cuando NO hay componentes).
        // Borra los componentes viejos y guarda los nuevos en DOS SaveChanges,
        // para no chocar con el índice único (referencia, producto).
        public void GuardarPaquete(int supplierId, string referenciaProveedor,
                                   List<SupplierProductReferenceComponent> componentes)
        {
            var referencia = _context.SupplierProductReferences
                .Include(r => r.Componentes)
                .FirstOrDefault(r => r.SupplierId == supplierId
                                  && r.ReferenciaProveedor == referenciaProveedor);

            if (referencia is null)
            {
                referencia = new SupplierProductReference
                {
                    SupplierId = supplierId,
                    ReferenciaProveedor = referenciaProveedor,
                    ProductId = null,
                    UltimoCosto = 0,
                    FechaUltimaCompra = null
                };
                _context.SupplierProductReferences.Add(referencia);
            }

            // 1) borrar los componentes viejos y confirmar
            foreach (var viejo in referencia.Componentes.ToList())
                _context.SupplierProductReferenceComponents.Remove(viejo);
            _context.SaveChanges();

            // 2) agregar los nuevos
            foreach (var c in componentes)
            {
                referencia.Componentes.Add(new SupplierProductReferenceComponent
                {
                    ProductId = c.ProductId,
                    UnidadesPorPaquete = c.UnidadesPorPaquete,
                    PorcentajeCosto = c.PorcentajeCosto
                });
            }

            referencia.ProductId = null;   // es un paquete: sin producto único
            _context.SaveChanges();
        }

        // Registrar la equivalencia por primera vez (cuando aparece un código nuevo
        // de este proveedor, conectado a un producto ya existente o recién creado)
        public void AgregarReferencia(int productId, int supplierId, string referenciaProveedor, decimal costoInicial)
        {
            bool yaExiste = _context.SupplierProductReferences
                .Any(spr => spr.SupplierId == supplierId && spr.ReferenciaProveedor == referenciaProveedor);

            if (yaExiste)
                throw new System.InvalidOperationException(
                    $"Ya existe una referencia '{referenciaProveedor}' para este proveedor.");

            _context.SupplierProductReferences.Add(new SupplierProductReference
            {
                ProductId = productId,
                SupplierId = supplierId,
                ReferenciaProveedor = referenciaProveedor,
                UltimoCosto = costoInicial,
                FechaUltimaCompra = System.DateTime.UtcNow,
                // NUEVO (Fase 1): toda referencia nace con su componente (1 unidad, 100%),
                // así queda consistente con las referencias migradas.
                Componentes = new List<SupplierProductReferenceComponent>
                {
                    new SupplierProductReferenceComponent
                    {
                        ProductId = productId,
                        UnidadesPorPaquete = 1,
                        PorcentajeCosto = 100
                    }
                }
            });
            _context.SaveChanges();
        }

        // Actualizar el último costo conocido (se llamaría cada vez que llega una
        // compra nueva de este producto a este proveedor, para mantenerlo al día)
        public void ActualizarUltimoCosto(int supplierId, string referenciaProveedor, decimal nuevoCosto)
        {
            var referencia = _context.SupplierProductReferences
                .FirstOrDefault(spr => spr.SupplierId == supplierId && spr.ReferenciaProveedor == referenciaProveedor);

            if (referencia is null)
                throw new System.InvalidOperationException("Esa referencia no existe todavía.");

            referencia.UltimoCosto = nuevoCosto;
            referencia.FechaUltimaCompra = System.DateTime.UtcNow;
            _context.SaveChanges();
        }
    }
}