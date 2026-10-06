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