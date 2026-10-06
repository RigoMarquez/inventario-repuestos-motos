using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    // ---------- PROVEEDORES ----------
    public class Supplier
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;   // Kanuni, Ayco, Auteco...
        public string? Contacto { get; set; }
        public string? Telefono { get; set; }

        // ---- Configuración de CÓMO este proveedor arma sus facturas/archivos ----
        // No cambia de una compra a otra: es una característica fija de la empresa.
        // El futuro importador automático usa esto para saber cómo leer cada archivo sin adivinar.

        public bool ColumnaDescuentoEsReal { get; set; } = true;    // true: el DCTO sí resta (Akita) | false: es informativo (Kanuni/Okla)
        

        public bool TotalLineaIncluyeIva { get; set; } = true;      // true: el Total de línea ya trae IVA (Ayco/Okla) | false: IVA aparte (Akita)
        

        public bool FleteEsLineaDeProducto { get; set; } = false;   // true: el flete viene como fila "FLETE" (DFG) - no crear ese producto
        

        public List<SupplierProductReference> Referencias { get; set; } = new();
        public List<PurchaseOrder> Ordenes { get; set; } = new();
    }
}
