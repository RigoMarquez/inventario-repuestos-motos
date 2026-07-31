using System.Windows;
using System.Windows.Controls;
using InventarioRepuestos.Models;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class PurchaseOrderView : Window
    {
        private readonly PurchaseOrderViewModel _viewModel;

        public PurchaseOrderView()
        {
            InitializeComponent();

            var productService = new InventarioRepuestos.Services.ProductService(App.DbContext);
            var supplierService = new InventarioRepuestos.Services.SupplierService(App.DbContext);
            var purchaseOrderService = new InventarioRepuestos.Services.PurchaseOrderService(App.DbContext);

            _viewModel = new PurchaseOrderViewModel(productService, supplierService, purchaseOrderService);

            DataContext = _viewModel;
        }

        private void BotonBuscarProducto_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.BuscarProducto();
        }

        private void BotonAgregarItem_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.AgregarItem();
        }

        private void BotonRegistrarCompra_Click(object sender, RoutedEventArgs e)
        {
            string usuario = string.IsNullOrWhiteSpace(TxtUsuario.Text) ? "Sin especificar" : TxtUsuario.Text;
            _viewModel.RegistrarCompra(usuario);
        }

        // Cada botón "Quitar" vive dentro de una fila del DataGrid de Items.
        // El truco para saber DE CUÁL fila vino el clic: el DataContext del botón,
        // dentro de una plantilla de fila, es automáticamente el objeto de esa fila
        // (en este caso, un PurchaseOrderItem) - WPF lo asigna solo.
        private void BotonQuitarItem_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var item = (PurchaseOrderItem)boton.DataContext;
            _viewModel.QuitarItem(item);
        }
    }
}
