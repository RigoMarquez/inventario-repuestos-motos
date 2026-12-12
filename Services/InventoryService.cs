using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using InventarioRepuestos.Data;
using InventarioRepuestos.Models;

namespace InventarioRepuestos.Services
{
    public class InventoryService
    {
        private readonly AppDbContext _context;

        public InventoryService(AppDbContext context)
        {
            _context = context;
        }
        // Ajuste manual de stock (suma o resta). costoUnitario es OPCIONAL: si no se
        // da (lo normal en un conteo físico), NO se toca CostoPromedio - asumir $0
        // distorsionaría el promedio hacia abajo; no tocarlo es la opción más neutral.
        public void RegistrarAjuste(int productId, decimal cantidad, TipoMovimiento tipo, string usuario, string? nota = null, decimal? costoUnitario = null)
        {
            if (tipo != TipoMovimiento.AjustePositivo && tipo != TipoMovimiento.AjusteNegativo)
                throw new ArgumentException("Este método es solo para ajustes manuales (AjustePositivo/AjusteNegativo).");

            var producto = _context.Products.Find(productId)
                ?? throw new InvalidOperationException("El producto no existe.");

            if (tipo == TipoMovimiento.AjustePositivo)
            {
                // Solo si se especificó un costo real, recalculamos el promedio ponderado
                // (misma fórmula que en PurchaseOrderService.RegistrarCompra)
                if (costoUnitario.HasValue)
                {
                    decimal valorStockViejo = producto.StockActual * producto.CostoPromedio;
                    decimal valorStockNuevo = cantidad * costoUnitario.Value;
                    decimal stockTotal = producto.StockActual + cantidad;

                    producto.CostoPromedio = stockTotal == 0
                        ? costoUnitario.Value
                        : (valorStockViejo + valorStockNuevo) / stockTotal;
                }
                // Si no se dio costo, CostoPromedio se queda exactamente igual - no se toca.

                producto.StockActual += cantidad;
            }
            else // AjusteNegativo
            {
                if (producto.StockActual < cantidad)
                    throw new InvalidOperationException(
                        $"No se puede ajustar: el producto solo tiene {producto.StockActual:0.##} unidades, se intentó restar {cantidad:0.##}.");

                producto.StockActual -= cantidad;
                // CostoPromedio nunca cambia al restar: quitar unidades no afecta
                // el costo promedio de las que quedan.
            }

            var movimiento = new InventoryMovement
            {
                ProductId = productId,
                Tipo = tipo,
                Cantidad = cantidad,
                Fecha = DateTime.UtcNow,
                Origen = "Ajuste manual",
                Usuario = usuario,
                Nota = nota
            };

            _context.InventoryMovements.Add(movimiento);
            _context.SaveChanges();
        }

        // ---------------- CONSULTAS DE HISTORIAL ----------------

        // Todo lo que le ha pasado a un producto, del más reciente al más antiguo
        public List<InventoryMovement> ObtenerHistorial(int productId)
        {
            return _context.InventoryMovements
                .Where(m => m.ProductId == productId)
                .OrderByDescending(m => m.Fecha)
                .ToList();
        }

        // Movimientos dentro de un rango de fechas (para reportes, ej. "todo lo que
        // entró/salió este mes")
        public List<InventoryMovement> ObtenerHistorialPorRango(DateTime desde, DateTime hasta)
        {
            return _context.InventoryMovements
                .Include(m => m.Product)
                .Where(m => m.Fecha >= desde && m.Fecha <= hasta)
                .OrderByDescending(m => m.Fecha)
                .ToList();
        }

        // Solo los ajustes manuales (útil para auditar "¿cuánto se ha corregido a mano
        // este mes?" - si hay muchos ajustes negativos, podría ser señal de que faltan
        // ventas por registrar dentro del sistema)
        public List<InventoryMovement> ObtenerAjustesManuales(DateTime desde, DateTime hasta)
        {
            return _context.InventoryMovements
                .Include(m => m.Product)
                .Where(m => m.Fecha >= desde && m.Fecha <= hasta
                            && (m.Tipo == TipoMovimiento.AjustePositivo || m.Tipo == TipoMovimiento.AjusteNegativo))
                .OrderByDescending(m => m.Fecha)
                .ToList();
        }

        public List<InventoryMovement> ObtenerUltimosMovimientos(int cantidad = 5)
        {
            return _context.InventoryMovements
                .Include(m => m.Product)
                .OrderByDescending(m => m.Fecha)
                .Take(cantidad)
                .ToList();
        }
    }
}