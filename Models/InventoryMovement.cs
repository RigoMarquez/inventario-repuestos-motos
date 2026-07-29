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

        // Relación FORMAL con el documento que originó este movimiento (antes solo era texto libre).
        // Ambas son "int?" (opcionales) porque un movimiento viene de UNO de los dos, o de ninguno
        // (si es un ajuste manual, los dos quedan en null).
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
    /*
 * Un InventoryMovement (movimiento de inventario) SIEMPRE pertenece a UN SOLO
 * producto - no tiene sentido un movimiento que no diga a cuál producto le
 * entró o salió stock. Por eso tiene ProductId + Product (relación N:1),
 * igual que ya viste en Product.CategoryId o PurchaseOrderItem.ProductId.
 *
 * Al revés, un producto puede tener MUCHOS movimientos a lo largo del tiempo:
 * cada compra, cada venta, cada ajuste manual genera una fila nueva aquí.
 * Eso es Product.Movimientos - el historial completo de ese producto.
 *
 * Ejemplo: si compras 3 productos distintos en un mismo pedido, eso genera
 * 3 InventoryMovement separados (uno por producto), NO uno solo mezclado.
 */
}
/*
 * Ejemplo con datos reales - tabla InventoryMovements:
 *
 *   Id | ProductId          | Tipo           | Cantidad | Origen
 *   ---|--------------------|-----------------|----------|-----------------
 *   1  | 11 (Farola Kanuni) | Entrada         | 10       | "PurchaseOrder#5"
 *   2  | 11 (Farola Kanuni) | Salida          | 2        | "Sale#12"
 *   3  | 11 (Farola Kanuni) | AjusteNegativo  | 1        | "Ajuste manual"
 *   4  | 12 (Farola Ayco)   | Entrada         | 5        | "PurchaseOrder#5"
 *
 * Fíjate: el producto #11 (Farola Kanuni) tiene 3 filas distintas - una por
 * cada vez que le pasó algo (compra, venta, ajuste). El producto #12 tiene
 * solo 1 fila, porque solo le ha pasado una cosa hasta ahora.
 *
 * farolaKanuni.Movimientos -> trae las filas 1, 2 y 3 (donde ProductId = 11)
 * farolaAyco.Movimientos   -> trae solo la fila 4 (donde ProductId = 12)
 *
 * Con esto puedes reconstruir la historia completa: el producto #11 entró
 * con 10 unidades, se vendieron 2, se ajustó -1 a mano -> quedan 7 unidades,
 * y sabes EXACTAMENTE de dónde salió cada cambio, no solo el número final.
 */
