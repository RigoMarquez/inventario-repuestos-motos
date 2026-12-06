using InventarioRepuestos.DTOs;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace InventarioRepuestos.ViewModels
{
    public class DashboardViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;
        private readonly SupplierService _supplierService;
        private readonly InventoryService _inventoryService;

        public DashboardViewModel()
        {
            _productService = new ProductService(App.DbContext);
            _supplierService = new SupplierService(App.DbContext);
            _inventoryService = new InventoryService(App.DbContext);

            Cargar();
        }

        // ---------------- PROPIEDADES (con INotifyPropertyChanged, mismo patrón de siempre) ----------------

        private int _productosStockBajo;
        public int ProductosStockBajo
        {
            get => _productosStockBajo;
            set { _productosStockBajo = value; OnPropertyChanged(nameof(ProductosStockBajo)); }
        }

        private int _cantidadProductos;
        public int CantidadProductos
        {
            get => _cantidadProductos;
            set { _cantidadProductos = value; OnPropertyChanged(nameof(CantidadProductos)); }
        }

        private decimal _unidadesStock;
        public decimal UnidadesStock
        {
            get => _unidadesStock;
            set { _unidadesStock = value; OnPropertyChanged(nameof(UnidadesStock)); }
        }

        private int _cantidadProveedores;
        public int CantidadProveedores
        {
            get => _cantidadProveedores;
            set { _cantidadProveedores = value; OnPropertyChanged(nameof(CantidadProveedores)); }
        }

        private List<DashboardOperationDto> _ultimasOperaciones = new();
        public List<DashboardOperationDto> UltimasOperaciones
        {
            get => _ultimasOperaciones;
            set { _ultimasOperaciones = value; OnPropertyChanged(nameof(UltimasOperaciones)); }
        }

        // ---------------- MÉTODOS ----------------

        // Separado del constructor a propósito: así, si algún día quieres un
        // botón "Refrescar" en el dashboard, solo necesitas llamar Cargar()
        // de nuevo - como todas las propiedades ya notifican sus cambios, la
        // pantalla se actualizaría sola, sin tocar el XAML para nada.
        public void Cargar()
        {
            ProductosStockBajo = _productService.ProductosConStockBajo().Count;
            CantidadProductos = _productService.ContarProductosActivos();
            UnidadesStock = _productService.SumarStockActual();
            CantidadProveedores = _supplierService.ContarProveedores();

            var ultimosMovimientos = _inventoryService.ObtenerUltimosMovimientos(10);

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
                        Producto = movimiento.Product?.Nombre ?? "Producto desconocido",
                        Tipo = tipo,
                        Fecha = movimiento.Fecha,
                        Cantidad = movimiento.Cantidad
                    };
                })
                .ToList();
        }

        // ---------------- INotifyPropertyChanged ----------------
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string nombre) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
    }
}