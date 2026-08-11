using InventarioRepuestos.Data;
using InventarioRepuestos.DTOs;
using InventarioRepuestos.Models;
using InventarioRepuestos.Services;
using System.Windows;

namespace InventarioRepuestos
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            var productService = new ProductService(App.DbContext);

            int productosStockBajo = productService.ProductosConStockBajo().Count;

            TxtStockBajo.Text = productosStockBajo.ToString();

            int cantidadProductos = productService.ContarProductosActivos();

            TxtProductos.Text = cantidadProductos.ToString();

            decimal unidadesStock = productService.SumarStockActual();

            TxtUnidadesStock.Text = unidadesStock.ToString("N0");

            var supplierService = new SupplierService(App.DbContext);

            int cantidadProveedores = supplierService.ContarProveedores();
            TxtProveedores.Text = cantidadProveedores.ToString();

            var inventoryService = new InventoryService(App.DbContext);

            var ultimosMovimientos = inventoryService.ObtenerUltimosMovimientos(10);
            var operaciones = ultimosMovimientos.Select(movimiento =>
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
            }).ToList();

            UltimasOperacionesControl.ItemsSource = operaciones;
        }

        private void BotonCatalogo_Click(object sender, RoutedEventArgs e)
        {
            new Views.ProductListView().Show();
        }

        private void BotonRegistrarCompra_Click(object sender, RoutedEventArgs e)
        {
            new Views.PurchaseOrderView().Show();
        }

        private void BotonRegistrarVenta_Click(object sender, RoutedEventArgs e)
        {
            new Views.SaleView().Show();
        }

        private void BotonAjusteManual_Click(object sender, RoutedEventArgs e)
        {
            new Views.InventoryAdjustmentView().Show();
        }

        private void BotonGestionProveedores_Click(object sender, RoutedEventArgs e)
        {
            new Views.SupplierManagementView().Show();
        }

        private void BotonGestionCategorias_Click(object sender, RoutedEventArgs e)
        {
            new Views.CategoryManagementView().Show();
        }

        private void BotonCompatibilidad_Click(object sender, RoutedEventArgs e)
        {
            new Views.CompatibilityManagementView().Show();
        }

        private void BotonProductos_Click(object sender, RoutedEventArgs e)
        {
            new Views.ProductManagementView().Show();
        }

        private void BotonImportarFactura_Click(object sender, RoutedEventArgs e)
        {
            var ventanaPreview = new InventarioRepuestos.Import.ImportPreviewView();
            ventanaPreview.ShowDialog();
        }

        private void BotonInicio_Click(object sender, RoutedEventArgs e)
        {
            // Ya estamos en el panel principal.
        }
    }
}