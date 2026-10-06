using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace InventarioRepuestos.Models
{
    // ---------- PRODUCTO (la unidad real de inventario) ----------
    public class Product
    {
        public int Id { get; set; }
        public string Sku { get; set; } = string.Empty;      // código interno propio
        public string Nombre { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;   // Kanuni, Ayco... Misma pieza + marca distinta = Product distinto
        public int CategoryId { get; set; } //la relacion es: muchos productos pueden pertenecer a una categoria (N:1), pero una categoria puede tener muchos productos.
        public Category? Category { get; set; } //el objeto completo de la categoría (todos los atributos de la clase categoria) a la que pertenece este producto,
        
        public string? Descripcion { get; set; }   // texto largo del proveedor, ej: "CAPUCHON DE BUJIA ECO-100 DELUXE ROJO (TODOS LOS MODELOS) (SILICONA ALTA TEMPERATURA)"
                                                   // útil para búsquedas más finas y para no perder detalle técnico
        public decimal StockActual { get; set; }
        public decimal StockMinimo { get; set; }             // para alertas de reposición
        public decimal PrecioVenta { get; set; }
        public decimal CostoPromedio { get; set; }           // se recalcula con cada compra
        public bool Activo { get; set; } = true;
        
        [NotMapped]
        // Margen REAL sobre el precio de venta ((precio - costo) / precio); no es markup sobre el costo.
        public decimal Margen => PrecioVenta > 0 ? (PrecioVenta - CostoPromedio) / PrecioVenta : 0;

        // NUEVO: cuántos modelos de moto tiene este producto como compatibles.
        // OJO: esto solo sale bien si quien consultó el producto usó
        // .Include(p => p.Compatibilidades) - si no, Compatibilidades llega
        // vacía (no null, gracias al "= new()" de abajo) y esto daría 0
        // aunque en la base de datos SÍ existan compatibilidades reales.
        [NotMapped]
        public int CantidadCompatibilidades => Compatibilidades?.Count ?? 0;

        // Texto listo para mostrar en el botón del Catálogo, ej. "3 modelos"
        // o "Sin compatibilidad" si todavía no tiene ninguna.
        [NotMapped]
        public string TextoCompatibilidad =>
            CantidadCompatibilidades > 0 ? $"{CantidadCompatibilidades} modelos" : "Sin compatibilidad";

        public List<ProductCompatibility> Compatibilidades { get; set; } = new();
        // un producto puede tener muchas compatibilidades (ej. un carburador sirve para varios modelos de moto: AKT-125/NKD/SL/SPORT)
        public List<SupplierProductReference> ReferenciasProveedor { get; set; } = new();
        // un producto puede tener muchas referencias de proveedor (ej. la Farola Boxer tiene un código en Kanuni y otro distinto en Ayco)
        public List<InventoryMovement> Movimientos { get; set; } = new();
        // todo el historial de entradas y salidas de este producto (compras, ventas, ajustes manuales)
    }
}