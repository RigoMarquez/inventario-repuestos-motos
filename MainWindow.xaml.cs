using InventarioRepuestos.ViewModels;
using System.Windows;

namespace InventarioRepuestos
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            var viewModel = new DashboardViewModel();

            TxtStockBajo.Text = viewModel.ProductosStockBajo.ToString();

            TxtProductos.Text = viewModel.CantidadProductos.ToString();

            TxtUnidadesStock.Text = viewModel.UnidadesStock.ToString("N0");

            TxtProveedores.Text = viewModel.CantidadProveedores.ToString();

            UltimasOperacionesControl.ItemsSource = viewModel.UltimasOperaciones;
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

        private void BotonVerStockBajo_Click(object sender, RoutedEventArgs e)
        {
            var ventana = new Views.LowStockView();
            ventana.ShowDialog();
        }
    }
}