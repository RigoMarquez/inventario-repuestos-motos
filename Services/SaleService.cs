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

            // El total se calcula aquí mismo, para que nunca dependa de que quien
            // construyó el objeto Sale lo haya sumado bien a mano.
            venta.Total = venta.Items.Sum(i => i.Cantidad * i.PrecioUnitario);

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