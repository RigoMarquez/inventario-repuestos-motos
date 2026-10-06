using InventarioRepuestos.Models;

namespace InventarioRepuestos.Import
{
    // NUEVO (Fase 2): una pieza ya "resuelta" de una línea de factura.
    //  - Producto: a cuál producto del catálogo va.
    //  - UnidadesPorPaquete: cuántas piezas de ese producto trae 1 unidad facturada.
    //  - PorcentajeCosto: qué % del costo de la línea le toca (0..100).
    public class ComponenteResuelto
    {
        public Product Producto { get; set; } = null!;
        public decimal UnidadesPorPaquete { get; set; } = 1;
        public decimal PorcentajeCosto { get; set; } = 100;
    }
}
