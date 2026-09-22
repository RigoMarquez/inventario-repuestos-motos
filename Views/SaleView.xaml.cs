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

        // NUEVO: constructor sobrecargado - se usa cuando la venta se abre desde
        // el botón "Vender" del Catálogo, con el producto ya elegido. Reutiliza
        // el constructor de arriba (": this()") para no repetir la creación de
        // Services/ViewModel, y solo agrega el paso extra de precargar el producto.
        public SaleView(Product productoInicial) : this()
        {
            _viewModel.PrecargarProducto(productoInicial);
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

        // NUEVO: abre "Gestión de Compatibilidad" con el producto de esta fila
        // ya preseleccionado, igual que el botón del Catálogo. El DataContext
        // del botón (dentro de una fila del DataGrid) es el Product de esa fila.
        private void BotonCompatibilidad_Click(object sender, RoutedEventArgs e)
        {
            var boton = (Button)sender;
            var producto = (Product)boton.DataContext;
            new CompatibilityManagementView(producto).Show();
        }
    }
}
