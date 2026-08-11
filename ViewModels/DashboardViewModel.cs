using InventarioRepuestos.Data;
using InventarioRepuestos.DTOs;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;
using System.Collections.Generic;
using System.Linq;

namespace InventarioRepuestos.ViewModels
{
    internal class DashboardViewModel
    {
        private readonly ProductService _productService;
        private readonly SupplierService _supplierService;
        private readonly InventoryService _inventoryService;

        public int ProductosStockBajo { get; }
        public int CantidadProductos { get; }
        public decimal UnidadesStock { get; }
        public int CantidadProveedores { get; }

        public List<DashboardOperationDto> UltimasOperaciones { get; }

        public DashboardViewModel()
        {
            _productService = new ProductService(App.DbContext);
            _supplierService = new SupplierService(App.DbContext);
            _inventoryService = new InventoryService(App.DbContext);

            ProductosStockBajo =
                _productService.ProductosConStockBajo().Count;

            CantidadProductos =
                _productService.ContarProductosActivos();

            UnidadesStock =
                _productService.SumarStockActual();

            CantidadProveedores =
                _supplierService.ContarProveedores();

            var ultimosMovimientos =
                _inventoryService.ObtenerUltimosMovimientos(10);

            UltimasOperaciones = ultimosMovimientos
                .Select(movimiento =>
                {
                    string tipo;

                    if (movimiento.Tipo == TipoMovimiento.Entrada)
                        tipo = "Compra";
                    else if (movimiento.Tipo == TipoMovimiento.Salida)
                        tipo = "Venta";
                    else
                        tipo = "Ajuste";

                    return new DashboardOperationDto
                    {
                        Producto = movimiento.Product?.Nombre
                                   ?? "Producto desconocido",

                        Tipo = tipo,

                        Fecha = movimiento.Fecha,

                        Cantidad = movimiento.Cantidad
                    };
                })
                .ToList();
        }
    }
}