using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using InventarioRepuestos.Data;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Services
{
    public class PurchaseOrderService
    {
        private readonly AppDbContext _context;

        public PurchaseOrderService(AppDbContext context)
        {
            _context = context;
        }

        // ---------------- CRUD BÁSICO ----------------

        public PurchaseOrder? ObtenerPorId(int id)
        {
            return _context.PurchaseOrders
                .Include(po => po.Supplier)
                .Include(po => po.Items)
                    .ThenInclude(i => i.Product)
                .FirstOrDefault(po => po.Id == id);
        }

        public List<PurchaseOrder> ObtenerTodos()
        {
            return _context.PurchaseOrders
                .Include(po => po.Supplier)
                .ToList();
        }

        // ---------------- EL MÉTODO MÁS IMPORTANTE ----------------

        // Registra una orden de compra COMPLETA: calcula el costo real de cada item
        // (con el prorrateo de flete/impuesto, según cómo formatee sus facturas ESTE
        // proveedor en particular), actualiza el stock y el costo promedio de cada
        // producto, y deja el rastro en InventoryMovement.
        //
        // Se asume que "orden" ya viene con su Supplier asignado y su lista de Items
        // llena (Cantidad, SubtotalFactura, DescuentoFactura, TotalFactura de cada uno,
        // tal cual salen de la factura) - lo que faltaba calcular es CostoUnitarioFinal.
        public void RegistrarCompra(PurchaseOrder orden, string usuario)
        {
            // Necesitamos el Supplier completo para saber cómo se comporta su formato
            var proveedor = _context.Suppliers.Find(orden.SupplierId)
                ?? throw new InvalidOperationException("El proveedor no existe.");

            // 1. Sumar el "peso" total del pedido, para prorratear. El peso es
            //    PesoProrrateo si viene (> 0); si no, la Cantidad (así los ítems
            //    normales se comportan EXACTAMENTE igual que antes).
            decimal pesoTotalPedido = orden.Items.Sum(i => i.PesoProrrateo > 0 ? i.PesoProrrateo : i.Cantidad);

            if (pesoTotalPedido == 0)
                throw new InvalidOperationException("El pedido no tiene items con cantidad.");

            // 2. Decidir qué se prorratea, según la bandera del proveedor
            //    (esto es exactamente la fórmula que diseñamos con las facturas reales)
            decimal montoAProrratear = orden.Flete + orden.OtrosGastos;

            if (!proveedor.TotalLineaIncluyeIva)
            {
                // El IVA no viene incluido en el TotalFactura de cada línea ->
                // hay que prorratearlo también, junto con el flete
                montoAProrratear += orden.Impuesto + orden.ImpuestoConsumo;
            }
            // Si TotalLineaIncluyeIva = true, el IVA ya viene sumado dentro de cada
            // TotalFactura, así que NO se vuelve a prorratear aparte (evita duplicarlo).

            decimal prorrateoPorPeso = montoAProrratear / pesoTotalPedido;

            // 3. Calcular el CostoUnitarioFinal de cada item, y actualizar cada producto
            foreach (var item in orden.Items)
            {
                // Peso del ítem (respaldo: Cantidad). Un ítem de paquete puede
                // absorber una parte distinta del flete que un ítem normal.
                decimal pesoItem = item.PesoProrrateo > 0 ? item.PesoProrrateo : item.Cantidad;
                decimal costoBaseUnitario = item.TotalFactura / item.Cantidad;
                item.CostoUnitarioFinal = costoBaseUnitario + (prorrateoPorPeso * pesoItem / item.Cantidad);

                var producto = _context.Products.Find(item.ProductId)
                    ?? throw new InvalidOperationException($"El producto {item.ProductId} no existe.");

                // 3a. Recalcular el costo promedio ponderado
                //     (stock viejo a su costo viejo + stock nuevo a su costo nuevo, dividido entre el total)
                decimal valorStockViejo = producto.StockActual * producto.CostoPromedio;
                decimal valorStockNuevo = item.Cantidad * item.CostoUnitarioFinal;
                decimal stockTotal = producto.StockActual + item.Cantidad;

                producto.CostoPromedio = stockTotal == 0
                    ? item.CostoUnitarioFinal
                    : (valorStockViejo + valorStockNuevo) / stockTotal;

                // 3b. Actualizar el stock
                producto.StockActual = stockTotal;

                // 3c. Dejar el rastro en InventoryMovement, formalmente conectado a este pedido
                var movimiento = new InventoryMovement
                {
                    ProductId = producto.Id,
                    Tipo = TipoMovimiento.Entrada,
                    Cantidad = item.Cantidad,
                    Fecha = orden.Fecha,
                    // NO asignamos PurchaseOrderId = orden.Id aquí, porque orden.Id
                    // todavía es 0 (el pedido es nuevo, no se ha guardado todavía -
                    // la base de datos solo le asigna un Id real al momento de guardar).
                    // En vez de eso, agregamos el movimiento a la lista de navegación
                    // de la orden: EF Core detecta esta relación y, cuando guarde,
                    // resuelve solo el PurchaseOrderId correcto - sin importar que
                    // en este momento el pedido todavía no tenga Id asignado.
                    // Origen ya no hace falta con un Id de pedido escrito a mano:
                    // ahora la conexión real y confiable vive en PurchaseOrderId,
                    // resuelta automáticamente por la relación de navegación.
                    Origen = "Compra a proveedor",
                    Usuario = usuario
                };
                orden.MovimientosGenerados.Add(movimiento);
            }

            orden.Estado = EstadoOrden.Recibida;

            if (orden.Id == 0)
                _context.PurchaseOrders.Add(orden);

            _context.SaveChanges();
        }
    }
}