using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    // LA TABLA CLAVE: equivalencia entre TU producto y la referencia que usa cada proveedor.
    // Esto es lo que permite que el sistema sepa que "KAN-4521" (Kanuni) y "AYC-889" (Ayco)
    // son el MISMO producto interno cuando lee el archivo de cada uno.
    public class SupplierProductReference
    {
        public int Id { get; set; }

        // NUEVO (Fase 1): nullable. Un código de proveedor PUEDE ser un "paquete"
        // (ej. una caja que trae 2 piezas distintas) y entonces no apunta a un
        // único producto. Para las referencias normales sigue lleno (es el respaldo).
        public int? ProductId { get; set; }
        public Product? Product { get; set; }

        // NUEVO (Fase 1): las piezas que trae el código del proveedor.
        // Referencia normal = 1 componente (1 unidad, 100%).
        public List<SupplierProductReferenceComponent> Componentes { get; set; } = new();

        public int SupplierId { get; set; }
        public Supplier? Supplier { get; set; }

        public string ReferenciaProveedor { get; set; } = string.Empty;
        public decimal UltimoCosto { get; set; }
        public DateTime? FechaUltimaCompra { get; set; }
    }
}
