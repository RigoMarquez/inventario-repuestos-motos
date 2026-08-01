using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    public class Sale
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;
        public string? NumeroFactura { get; set; }
        public decimal Total { get; set; }
        public string? Usuario { get; set; }   // quién registró esta venta (antes se buscaba indirectamente en MovimientosGenerados)


        public List<SaleItem> Items { get; set; } = new(); //cada venta tiene varios items, cada uno con su producto, cantidad y precio unitario

        // Los InventoryMovement (salidas de stock) generados automáticamente a partir de esta venta.
        public List<InventoryMovement> MovimientosGenerados { get; set; } = new();
    }

    public class SaleItem
    {
        public int Id { get; set; }

        public int SaleId { get; set; }
        public Sale? Sale { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
    }
}
