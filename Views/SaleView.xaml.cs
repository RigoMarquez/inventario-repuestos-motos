using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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

            // NUEVO: si pegan texto, solo se permite si son caracteres válidos
            // (ver los filtros más abajo).
            DataObject.AddPastingHandler(TxtUsuario, TxtUsuario_OnPaste);
            DataObject.AddPastingHandler(TxtRecibido, TxtRecibido_OnPaste);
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
            // El ViewModel valida que no venga vacío (ya no se rellena solo).
            string usuario = TxtUsuario.Text.Trim();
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

        // ---- NUEVO: filtros de escritura de los campos ----

        // Usuario: solo letras y espacios (incluye tildes y ñ, para "Juan Pérez").
        private static readonly Regex PatronSoloLetras = new(@"^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ ]+$");
        // Recibido: solo números (pesos enteros, sin puntos ni comas).
        private static readonly Regex PatronSoloNumeros = new(@"^[0-9]+$");

        private void TxtUsuario_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !PatronSoloLetras.IsMatch(e.Text);
        }

        private void TxtRecibido_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !PatronSoloNumeros.IsMatch(e.Text);
        }

        private void TxtUsuario_OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)) ||
                !PatronSoloLetras.IsMatch((string)e.DataObject.GetData(typeof(string))))
            {
                e.CancelCommand();
            }
        }

        private void TxtRecibido_OnPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)) ||
                !PatronSoloNumeros.IsMatch((string)e.DataObject.GetData(typeof(string))))
            {
                e.CancelCommand();
            }
        }
    }
}
