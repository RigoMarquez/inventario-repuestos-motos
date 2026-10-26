using InventarioRepuestos.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Services
{
    public class SaleService
    {
        private readonly AppDbContext _context;
        public SaleService(AppDbContext context)
        {
            _context = context;
        }

        // ---------------- EL MÉTODO PRINCIPAL: REGISTRAR UNA VENTA ----------------
        public void RegistrarVenta(Sale venta, string usuario)
        {
            // Validar que la venta tenga items
            if (venta.Items == null || !venta.Items.Any())
                throw new InvalidOperationException("La venta debe tener al menos un item.");

            venta.Usuario = usuario;

            // Validar stock y actualizarlo
            foreach (var item in venta.Items)
            {
                var producto = _context.Products.Find(item.ProductId)
                    ?? throw new InvalidOperationException($"El producto con ID {item.ProductId} no existe.");

                if (producto.StockActual < item.Cantidad)
                    throw new InvalidOperationException(
                        $"No hay suficiente stock para el producto {producto.Nombre}. Stock actual: {producto.StockActual}, cantidad solicitada: {item.Cantidad}.");

                // Restar del stock
                producto.StockActual -= item.Cantidad;

                // Crear movimiento de inventario - se agrega SOLO a la lista de navegación
                // de la venta; EF Core lo inserta solo al guardar, no hace falta además
                // agregarlo a _context.InventoryMovements por separado (sería redundante).
                var movimiento = new InventoryMovement
                {
                    ProductId = item.ProductId,
                    Tipo = TipoMovimiento.Salida,
                    Cantidad = item.Cantidad,
                    Fecha = DateTime.UtcNow,
                    Origen = "Venta",
                    Usuario = usuario,
                    // CORREGIDO: antes decía "Venta ID: {venta.Id}, ..." aquí mismo,
                    // pero en este punto venta.Id TODAVÍA vale 0 (Postgres solo le
                    // asigna el Id real al insertar la fila, en el SaveChanges() de
                    // más abajo) - por eso todas las notas viejas mostraban "Venta ID: 0".
                    // Dejamos la nota SIN el Id por ahora, y la completamos después.
                    Nota = $"Producto: {producto.Nombre}"
                };
                venta.MovimientosGenerados.Add(movimiento);
            }

            // El subtotal y el total se calculan aquí mismo, para que nunca
            // dependan de que quien construyó el objeto Sale los haya sumado
            // bien a mano. El Total SIEMPRE es neto: Subtotal - Descuento.
            venta.Subtotal = venta.Items.Sum(i => i.Cantidad * i.PrecioUnitario);

            if (venta.Descuento < 0)
                throw new InvalidOperationException("El descuento no puede ser negativo.");

            if (venta.Descuento > 0 && venta.Descuento >= venta.Subtotal)
                throw new InvalidOperationException("El descuento debe ser menor que el subtotal de la venta.");

            venta.Total = venta.Subtotal - venta.Descuento;

            // Guardar la venta y los cambios en el stock
            _context.Sales.Add(venta);
            _context.SaveChanges();

            // NUEVO: recién AQUÍ venta.Id ya tiene su valor real (asignado por
            // Postgres en el SaveChanges de arriba) - completamos la Nota de
            // cada movimiento con el Id correcto, antes de guardar de nuevo.
            foreach (var movimiento in venta.MovimientosGenerados)
            {
                movimiento.Nota = $"Venta ID: {venta.Id}, {movimiento.Nota}";
            }

            // El NumeroFactura se genera AQUÍ, no antes - porque venta.Id solo
            // existe DESPUÉS de que SaveChanges() lo asigne (antes de guardar,
            // Id vale 0 para cualquier registro nuevo). Es automático, único
            // (viene del Id autogenerado por Postgres) y secuencial - ya no
            // depende de que el usuario escriba nada a mano.
            venta.NumeroFactura = $"V-{venta.Id:D6}";   // ej: "V-000001", "V-000002"...
            _context.SaveChanges();   // segundo guardado, ahora con el número Y la nota ya corregidos
        }

        // ---------------- MÉTODOS AUXILIARES ----------------

        // Método para obtener todas las ventas
        public List<Sale> ObtenerTodas()
        {
            return _context.Sales
                .Include(s => s.Items)
                    .ThenInclude(i => i.Product)
                .Include(s => s.MovimientosGenerados)
                .ToList();
        }

        // Método para obtener una venta por ID
        public Sale? ObtenerPorId(int id)
        {
            return _context.Sales
                .Include(s => s.Items)
                    .ThenInclude(i => i.Product)
                .Include(s => s.MovimientosGenerados)
                .FirstOrDefault(s => s.Id == id);
        }

        // Método para eliminar una venta (y revertir el stock)
        public void EliminarVenta(int id)
        {
            var venta = _context.Sales
                .Include(s => s.Items)
                .FirstOrDefault(s => s.Id == id)
                ?? throw new InvalidOperationException("La venta no existe.");

            // Revertir el stock y eliminar los movimientos generados
            foreach (var item in venta.Items)
            {
                var producto = _context.Products.Find(item.ProductId)
                    ?? throw new InvalidOperationException($"El producto con ID {item.ProductId} no existe.");

                producto.StockActual += item.Cantidad;

                var movimiento = _context.InventoryMovements
                    .FirstOrDefault(m => m.SaleId == venta.Id && m.ProductId == item.ProductId && m.Tipo == TipoMovimiento.Salida);

                if (movimiento != null)
                    _context.InventoryMovements.Remove(movimiento);
            }

            _context.Sales.Remove(venta);
            _context.SaveChanges();
        }

        // ---------------- ANULAR UNA VENTA (sin borrarla) ----------------

        // A diferencia de EliminarVenta (que borra el registro), AnularVenta
        // CONSERVA la venta y su número de factura para trazabilidad; solo la
        // marca como anulada, devuelve el stock y deja el rastro en el historial.
        public void AnularVenta(int ventaId)
        {
            var venta = _context.Sales
                .Include(s => s.Items)
                .FirstOrDefault(s => s.Id == ventaId)
                ?? throw new InvalidOperationException("La venta no existe.");

            if (venta.EstaAnulada)
                throw new InvalidOperationException($"La venta {venta.NumeroFactura} ya está anulada.");

            foreach (var item in venta.Items)
            {
                var producto = _context.Products.Find(item.ProductId)
                    ?? throw new InvalidOperationException($"El producto con ID {item.ProductId} no existe.");

                // 1. Devolver el stock que la venta había restado.
                producto.StockActual += item.Cantidad;

                // 2. Movimiento nuevo que compensa la devolución (así todo cambio
                //    de stock queda respaldado por un movimiento, como en el resto
                //    del sistema). El movimiento de Salida original NO se borra.
                _context.InventoryMovements.Add(new InventoryMovement
                {
                    ProductId = item.ProductId,
                    Tipo = TipoMovimiento.AjustePositivo,
                    Cantidad = item.Cantidad,
                    Fecha = DateTime.UtcNow,
                    SaleId = venta.Id,
                    Origen = "Anulación de venta",
                    ReferenciaDocumento = venta.NumeroFactura,
                    Nota = $"Devolución de stock por anulación de la venta {venta.NumeroFactura}. Producto: {producto.Nombre}"
                });

                // 3. Marcar el movimiento original de esa venta como revertido
                //    (no se borra, para no perder el rastro de que ocurrió).
                var salida = _context.InventoryMovements
                    .FirstOrDefault(m => m.SaleId == venta.Id
                                      && m.ProductId == item.ProductId
                                      && m.Tipo == TipoMovimiento.Salida);

                if (salida is not null)
                    salida.Nota = $"{salida.Nota} [REVERTIDO por anulación]";
            }

            // 4. Marcar la venta como anulada (el número de factura se conserva).
            venta.EstaAnulada = true;
            venta.FechaAnulacion = DateTime.UtcNow;

            _context.SaveChanges();
        }

        // ---------------- MÉTODOS DE CONSULTA DE HISTORIAL ----------------

        // Obtener todas las ventas dentro de un rango de fechas
        public List<Sale> ObtenerVentasPorRango(DateTime desde, DateTime hasta)
        {
            return _context.Sales
                .Include(s => s.Items)
                    .ThenInclude(i => i.Product)
                .Where(s => s.Fecha >= desde && s.Fecha <= hasta)
                .OrderByDescending(s => s.Fecha)
                .ToList();
        }

        // Obtener todas las ventas de un producto específico
        public List<Sale> ObtenerVentasPorProducto(int productId)
        {
            return _context.Sales
                .Include(s => s.Items)
                    .ThenInclude(i => i.Product)
                .Where(s => s.Items.Any(i => i.ProductId == productId))
                .OrderByDescending(s => s.Fecha)
                .ToList();
        }

        // Obtener todas las ventas realizadas por un usuario específico
        // (ahora consulta directo Sale.Usuario, ya no depende de los movimientos)
        public List<Sale> ObtenerVentasPorUsuario(string usuario)
        {
            return _context.Sales
                .Include(s => s.Items)
                    .ThenInclude(i => i.Product)
                .Where(s => s.Usuario == usuario)
                .OrderByDescending(s => s.Fecha)
                .ToList();
        }
    }
}