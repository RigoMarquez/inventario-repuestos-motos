using InventarioRepuestos.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventarioRepuestos.Models
{
    // ---------- ÓRDENES DE COMPRA (lo que llega de cada proveedor) ----------
    public enum EstadoOrden { Pendiente, Recibida, Cancelada }

    // Orden de compra: lo que llega de cada proveedor
    public class PurchaseOrder
    {
        public int Id { get; set; }

        public int SupplierId { get; set; }
        public Supplier? Supplier { get; set; }

        public DateTime Fecha { get; set; }
        public string? NumeroFactura { get; set; }

        // Se prorratean entre los items para calcular el costo REAL de cada unidad
        public decimal Flete { get; set; }
        public decimal Descuento { get; set; }        // informativo: suma de descuentos de línea, para validar contra la factura
        public decimal OtrosGastos { get; set; }
        public decimal Impuesto { get; set; }          // IVA total de la factura. Como el negocio NO es responsable de IVA,
                                                       // este valor se convierte en costo real y se prorratea igual que el Flete
                                                       // (excepto cuando Supplier.TotalLineaIncluyeIva = true, ahí ya viene
                                                       // incluido dentro de TotalFactura de cada línea, y no se prorratea aparte)

        public decimal ImpuestoConsumo { get; set; }   // impuesto al consumo (distinto al IVA) - raro en repuestos, pero algunas
                                                       // facturas (DFG) lo desglosan aparte. Se trata igual que el Impuesto (IVA):
                                                       // costo real si no se puede reclamar, se prorratea si no viene por línea.

        public decimal RetencionFuente { get; set; }   // Retención en la fuente (vista en Akita y DFG). NO es costo del producto:
                                                       // es un valor que TÚ retienes de lo que le pagas al proveedor y declaras
                                                       // aparte ante la DIAN. No se prorratea ni afecta CostoUnitarioFinal,
                                                       // solo se guarda para que el "neto a pagar" cuadre con la factura real.

        public EstadoOrden Estado { get; set; } = EstadoOrden.Pendiente;

        public List<PurchaseOrderItem> Items { get; set; } = new();
        /*
         Una orden de compra tiene muchos ítems — cada ítem es un producto distinto dentro de ese mismo pedido, con su propia cantidad y 
        su propio costo. Por ejemplo, si le compras a Kanuni en un solo pedido: 10 capuchones de bujía, 1 carburador, 
        6 comandos derechos — eso son 3 PurchaseOrderItem distintos, todos perteneciendo a la misma PurchaseOrder (mismo pedido, 
        misma fecha, mismo flete a repartir entre los tres).
         */

        // Los InventoryMovement (entradas de stock) que se generaron a partir de este pedido.
        // Mismo patrón 1:N que ya conoces: esta orden puede tener MUCHOS movimientos asociados
        // (uno por cada producto distinto que traía el pedido).
        public List<InventoryMovement> MovimientosGenerados { get; set; } = new();
    }

    public class PurchaseOrderItem
    {
        public int Id { get; set; }

        public int PurchaseOrderId { get; set; }
        public PurchaseOrder? PurchaseOrder { get; set; } // cada PurchaseOrderItem pertenece a UNA SOLA orden de compra (relación N:1)

        public int ProductId { get; set; }
        public Product? Product { get; set; } // cada PurchaseOrderItem se refiere a UN SOLO producto (relación N:1) 

        public decimal Cantidad { get; set; }

        public string? ReferenciaProveedorUsada { get; set; }   // ej. "IMCAP11" — el código exacto usado en ESTA compra puntual,
                                                                // por si el proveedor cambia sus códigos con el tiempo

        // ---- Estos 3 vienen DIRECTO de la factura del proveedor, tal cual, sin calcular nada ----
        // Ej. tu factura de Kanuni: columnas SUBTOTAL, DCTO, TOTAL ya vienen resueltas por ellos.
        public decimal SubtotalFactura { get; set; }      // subtotal de la línea, antes de dcto
        public decimal DescuentoFactura { get; set; }      // valor o % de dcto que ya aplicó el proveedor
        public decimal TotalFactura { get; set; }           // total de la línea, según la factura (= CostoUnitarioBase * Cantidad, ya con dcto)

        // ---- Este SÍ lo calcula el sistema, solo si hace falta ----
        // = (TotalFactura / Cantidad) + prorrateo de Flete/OtrosGastos del PurchaseOrder (si el proveedor no los desglosó por línea).
        // Si el pedido no tiene flete/gastos extra, CostoUnitarioFinal = TotalFactura / Cantidad, sin ningún cálculo adicional.
        public decimal CostoUnitarioFinal { get; set; }

        // NUEVO (Fase 1): "peso" del ítem para repartir el flete/IVA del pedido.
        // Un ítem normal pesa = Cantidad (comportamiento de siempre). Un ítem que
        // venga de un paquete (fase 2) puede pesar distinto.
        public decimal PesoProrrateo { get; set; }
    }
    /*
     Si algo describe "quién es" (una entidad que existe independientemente de cualquier transacción) → va en su propia tabla, una fila 
    por entidad. Si algo describe "qué pasó, cuándo, y con qué valores" (un evento que se repite en el tiempo) → va en otra tabla, una 
    fila por cada vez que ocurre. Supplier es el "quién", PurchaseOrder es el "qué pasó" — y por eso PurchaseOrder tiene un SupplierId 
    apuntando hacia Supplier (relación N:1, un proveedor puede tener muchas órdenes), en vez de estar todo mezclado en una sola tabla.
     */
}

/*
* PurchaseOrder = el pedido completo (cabecera): quién es el proveedor, cuándo
* fue, y los valores que aplican a TODO el pedido (Flete, Descuento, Impuesto,
* ImpuestoConsumo, RetencionFuente) - datos que se repetirían idénticos en cada
* producto si los mezcláramos en una sola tabla, por eso van aparte, una sola vez.
*
* PurchaseOrderItem = cada línea (detalle): un producto específico dentro de
* ese pedido, con su propia cantidad y su propio costo. Un mismo PurchaseOrder
* tiene MUCHOS PurchaseOrderItem (uno por cada producto distinto comprado en
* ese pedido) - por eso PurchaseOrder.Items es una lista.
*
* Cada PurchaseOrderItem, a su vez, necesita DOS relaciones N:1 para tener
* sentido completo: hacia PurchaseOrder (¿de cuál pedido es esta línea?) y
* hacia Product (¿cuál producto tuyo es?) - mismo patrón que ya viste en
* SupplierProductReference con Product y Supplier.
*
* Es el patrón estándar "cabecera + detalle" que se usa en cualquier sistema
* de facturación o compras: una tabla para "el documento completo", otra para
* "cada línea dentro de ese documento".
*/

//PurchaseOrder = la cabecera: la info que aplica una sola vez a todo el documento completo (proveedor, fecha, flete, impuestos del pedido
//entero).

//PurchaseOrderItem = el detalle: la info que se repite una vez por cada línea/producto dentro de ese documento (qué producto, cuánta
//cantidad, a qué costo).
