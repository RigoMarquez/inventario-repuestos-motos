using System.Windows;
using System.Windows.Controls;
using InventarioRepuestos.Models;
using InventarioRepuestos.ViewModels;

namespace InventarioRepuestos.Views
{
    public partial class SaleView : Window
    {
        private readonly SaleViewModel _viewModel;

        public SaleView()
        {
            InitializeComponent();

            var productService = new InventarioRepuestos.Services.ProductService(App.DbContext);
            var saleService = new InventarioRepuestos.Services.SaleService(App.DbContext);

            _viewModel = new SaleViewModel(productService, saleService);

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

        private void BotonRegistrarVenta_Click(object sender, RoutedEventArgs e)
        {
            string usuario = string.IsNullOrWhiteSpace(TxtUsuario.Text) ? "Sin especificar" : TxtUsuario.Text;
            _viewModel.RegistrarVenta(usuario);

            // Si la venta se registró con éxito, UltimaVentaRegistrada trae el
            // objeto completo - abrimos el recibo automáticamente con esos datos.
            if (_viewModel.UltimaVentaRegistrada is not null)
            {
                new ReceiptView(_viewModel.UltimaVentaRegistrada).Show();
            }
        }

        private void BotonQuitarItem_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var item = (SaleItem)boton.DataContext;
            _viewModel.QuitarItem(item);
        }
    }
}
