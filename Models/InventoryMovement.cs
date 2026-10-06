using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    // ---------- MOVIMIENTOS DE INVENTARIO (el historial de todo lo que entra/sale) ----------
    public enum TipoMovimiento { Entrada, Salida, AjustePositivo, AjusteNegativo }

    public class InventoryMovement
    {
        public int Id { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public TipoMovimiento Tipo { get; set; }
        public decimal Cantidad { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        public int? PurchaseOrderId { get; set; }   // si este movimiento vino de una COMPRA (entrada de stock)
        public PurchaseOrder? PurchaseOrder { get; set; }

        public int? SaleId { get; set; }            // si este movimiento vino de una VENTA registrada en el sistema (salida de stock)
        public Sale? Sale { get; set; }

        // Se mantienen como respaldo/contexto adicional en texto, ej. para ajustes manuales
        // que no tienen PurchaseOrder ni Sale asociado ("Ajuste manual", "Conteo físico", etc.)
        public string? Origen { get; set; }
        public string? ReferenciaDocumento { get; set; }
        public string? Usuario { get; set; }
        public string? Nota { get; set; }
    }
}

