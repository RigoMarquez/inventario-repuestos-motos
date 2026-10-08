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
        public decimal Impuesto { get; set; }          // IVA total: como no somos responsables de IVA, es costo real y se prorratea
                                                       // (excepto si Supplier.TotalLineaIncluyeIva = true, que ya viene en TotalFactura)
        public decimal ImpuestoConsumo { get; set; }   // impuesto al consumo (DFG lo desglosa); se trata igual que el IVA
        public decimal RetencionFuente { get; set; }   // NO es costo: se retiene y se declara aparte. No se prorratea ni afecta CostoUnitarioFinal
        public EstadoOrden Estado { get; set; } = EstadoOrden.Pendiente;

        public List<PurchaseOrderItem> Items { get; set; } = new();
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

        public string? ReferenciaProveedorUsada { get; set; }  // código exacto del proveedor usado en ESTA compra (puede cambiar con el tiempo)
    
        public decimal SubtotalFactura { get; set; }      // subtotal de la línea, antes de dcto
        public decimal DescuentoFactura { get; set; }      // valor o % de dcto que ya aplicó el proveedor
        public decimal TotalFactura { get; set; }           // total de la línea, según la factura (= CostoUnitarioBase * Cantidad, ya con dcto)
        // Costo real de la unidad = (TotalFactura / Cantidad) * factor, donde
        // factor = 1 + (Flete + OtrosGastos + IVA si la línea no lo incluye) / suma
        // de los TotalFactura de las líneas. El reparto es proporcional al VALOR de
        // la línea, no por unidad.
        public decimal CostoUnitarioFinal { get; set; }

        // NUEVO (Fase 1): "peso" del ítem para repartir el flete/IVA del pedido.
        // Un ítem normal pesa = Cantidad (comportamiento de siempre). Un ítem que
        // venga de un paquete (fase 2) puede pesar distinto.
        public decimal PesoProrrateo { get; set; }
    }
}
