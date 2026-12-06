using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    // Componentes de un código de proveedor que representa un paquete:
    // un COMPONENTE es una de las piezas que trae un código del proveedor.
    // Ej. la caja de carcasas trae 2 componentes (velocímetro y farola).
    // Las referencias "normales" (1 producto, 1 unidad) tendrán 1 solo componente.
    public class SupplierProductReferenceComponent
    {
        public int Id { get; set; }

        public int SupplierProductReferenceId { get; set; }
        public SupplierProductReference? SupplierProductReference { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        // Cuántas piezas de ESTE producto trae UNA unidad facturada del proveedor.
        // Ej. 10 en la caja de bujías; 1 en cada babero.
        public decimal UnidadesPorPaquete { get; set; } = 1;

        // Qué porcentaje del costo de la línea le toca a este componente.
        // Se guarda como número 0..100 (ej. 50.0000). Los % de un paquete suman 100.
        public decimal PorcentajeCosto { get; set; } = 100;
    }
}
